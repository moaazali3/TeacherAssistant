import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios';
import { toast } from 'sonner';
import { getTenantSlug, tenantPath, platformPath } from './tenant';
import { isStaffRole, type AuthResponseDto } from '@/features/auth/types';

/**
 * Unified API Response structure matching the backend's ApiResponse<T>
 */
export interface ApiResponse<T = unknown> {
  success: boolean;
  message: string;
  data?: T;
  errors?: string[];
}

const API_BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5014/api/v1';

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

/**
 * Request Interceptor:
 * 1. Attaches X-Tenant header when a tenant slug is resolved from the URL/subdomain,
 *    or from the logged-in instructor's tenantSubdomain when managing from the platform control panel.
 * 2. Attaches JWT Bearer token from localStorage when available.
 */
apiClient.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    let slug = getTenantSlug();

    // If on the platform domain (no slug in host/path), check if a logged-in instructor owns a tenant
    if (!slug) {
      try {
        const storedUser = localStorage.getItem('auth_user');
        if (storedUser) {
          const user = JSON.parse(storedUser);
          if (user?.tenantSubdomain) {
            slug = user.tenantSubdomain;
          }
        }
      } catch {
        // ignore parsing errors
      }
    }

    if (slug) {
      config.headers['X-Tenant'] = slug;
    }

    const token = localStorage.getItem('auth_token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }

    return config;
  },
  (error) => Promise.reject(error)
);

/**
 * Response Interceptor:
 * 1. On 429 Too Many Requests:
 *    - Displays a sonner toast with Arabic text ("محاولات كتير، حاول بعد دقيقة" or backend message).
 *    - Dispatches 'api:rate-limited' window event to trigger 30s cooldowns on relevant forms.
 * 2. On 401 Unauthorized:
 *    - First tries a silent refresh (finding #13): the 15-minute access token
 *      is exchanged for a fresh pair using the stored refresh token, and the
 *      original request is retried once. Parallel 401s share one refresh.
 *    - Only if the refresh fails (expired/revoked/no refresh token) does it
 *      clear the session, notify AuthContext, and redirect to login.
 *    Auth endpoints themselves (/auth/login, /auth/refresh, ...) never trigger
 *    a refresh — a 401 there means bad credentials, not an expired session.
 */

// Shared in-flight refresh so parallel 401s trigger exactly one refresh call.
let refreshPromise: Promise<AuthResponseDto> | null = null;

function refreshAccessToken(): Promise<AuthResponseDto> {
  if (refreshPromise) return refreshPromise;

  const storedRefreshToken = localStorage.getItem('refresh_token');
  if (!storedRefreshToken) {
    return Promise.reject(new Error('No refresh token available'));
  }

  // Bare axios call (NOT apiClient): a 401 from /auth/refresh must not
  // recurse into this interceptor. The refresh endpoint is tenant-agnostic
  // (server looks the token up cross-tenant), so no X-Tenant header is needed.
  refreshPromise = axios
    .post<ApiResponse<AuthResponseDto>>(`${API_BASE_URL}/auth/refresh`, {
      refreshToken: storedRefreshToken,
    })
    .then((res) => {
      if (!res.data.success || !res.data.data) {
        throw new Error(res.data.message || 'تعذر تجديد الجلسة');
      }
      return res.data.data;
    });

  // Release the slot once settled (both handlers so the derived promise never
  // carries an unhandled rejection).
  refreshPromise.then(
    () => {
      refreshPromise = null;
    },
    () => {
      refreshPromise = null;
    }
  );

  return refreshPromise;
}

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError<ApiResponse>) => {
    // Global 429 handling
    if (error.response?.status === 429) {
      const serverMsg = error.response.data?.message;
      const message =
        typeof serverMsg === 'string' && serverMsg.trim().length > 0
          ? serverMsg.trim()
          : 'محاولات كتير، حاول بعد دقيقة';

      toast.error(message, {
        id: 'global-rate-limit-toast',
        duration: 6000,
      });

      // Dispatch global rate limit event with 30s cooldown parameter
      window.dispatchEvent(
        new CustomEvent('api:rate-limited', {
          detail: {
            message,
            cooldownSeconds: 30,
            url: error.config?.url,
          },
        })
      );
    }

    // Global 401 handling — try a silent refresh first (finding #13).
    if (error.response?.status === 401) {
      const originalRequest = error.config as
        | (InternalAxiosRequestConfig & { _retry?: boolean })
        | undefined;
      const url = originalRequest?.url ?? '';
      const isAuthRequest =
        url.includes('/auth/login') ||
        url.includes('/auth/refresh') ||
        url.includes('/auth/register') ||
        url.includes('/auth/logout');

      if (!isAuthRequest && originalRequest && !originalRequest._retry) {
        try {
          const authData = await refreshAccessToken();
          localStorage.setItem('auth_token', authData.token);
          if (authData.refreshToken) {
            localStorage.setItem('refresh_token', authData.refreshToken);
          }

          originalRequest._retry = true;
          originalRequest.headers.Authorization = `Bearer ${authData.token}`;
          return apiClient(originalRequest);
        } catch {
          // Refresh failed (expired/revoked/no token) — fall through to the
          // session-clear + redirect below.
        }
      }

      let wasTeacher = false;
      try {
        const storedUser = localStorage.getItem('auth_user');
        if (storedUser) {
          const user = JSON.parse(storedUser);
          wasTeacher = isStaffRole(user?.role);
        }
      } catch {
        // ignore
      }

      localStorage.removeItem('auth_token');
      localStorage.removeItem('refresh_token');
      localStorage.removeItem('auth_user');

      // Dispatch custom event so AuthProvider can sync state without a hard reload
      window.dispatchEvent(new Event('auth:unauthorized'));

      const currentPath = window.location.pathname;
      const isAlreadyOnAuthPage =
        currentPath.includes('/login') ||
        currentPath.includes('/register');

      if (!isAlreadyOnAuthPage) {
        const slug = getTenantSlug();
        const loginUrl = slug ? tenantPath('/login') : (wasTeacher ? platformPath('/teacher/login') : platformPath('/'));
        window.location.href = loginUrl;
      }
    }

    return Promise.reject(error);
  }
);

/**
 * Helper to extract human-readable Arabic error messages from backend responses.
 */
export function getApiErrorMessage(error: unknown, fallback = 'حدث خطأ أثناء تنفيذ الطلب. يرجى المحاولة مرة أخرى.'): string {
  if (axios.isAxiosError(error)) {
    const apiResponse = error.response?.data as ApiResponse | undefined;
    if (apiResponse) {
      if (apiResponse.errors && apiResponse.errors.length > 0) {
        return apiResponse.errors.join(' | ');
      }
      if (apiResponse.message) {
        return apiResponse.message;
      }
    }
    if (error.message === 'Network Error') {
      return 'تعذر الاتصال بالخادم. يرجى التأكد من تشغيل الخادم والاتصال بالإنترنت.';
    }
  }

  if (error instanceof Error) {
    return error.message;
  }

  return fallback;
}

export { applyServerValidationErrors } from './form-errors';
export { useRateLimitCooldown } from './useRateLimitCooldown';
