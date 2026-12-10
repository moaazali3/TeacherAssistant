import React, { createContext, useState, useEffect, useCallback } from 'react';
import { apiClient, ApiResponse } from '@/lib/api';
import { authApi } from './api';
import {
  User,
  AuthResponseDto,
  LoginRequestDto,
  RegisterTeacherRequestDto,
  RegisterStudentRequestDto,
  normalizeUserRole,
} from './types';

interface AuthContextValue {
  user: User | null;
  token: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (dto: LoginRequestDto) => Promise<AuthResponseDto>;
  registerTeacher: (dto: RegisterTeacherRequestDto) => Promise<AuthResponseDto>;
  registerStudent: (dto: RegisterStudentRequestDto) => Promise<AuthResponseDto>;
  updateUserName: (name: string) => void;
  logout: () => void;
}

export const AuthContext = createContext<AuthContextValue | undefined>(undefined);

/**
 * Parses JWT token payload safely without external dependencies
 */
function decodeJwt(token: string): Record<string, unknown> | null {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const jsonPayload = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    return JSON.parse(jsonPayload);
  } catch {
    return null;
  }
}

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<User | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  // Initialize from localStorage on mount
  useEffect(() => {
    try {
      const storedToken = localStorage.getItem('auth_token');
      const storedUser = localStorage.getItem('auth_user');

      if (storedToken && storedUser) {
        // Validate token expiration if possible
        const payload = decodeJwt(storedToken);
        if (payload && typeof payload.exp === 'number') {
          const isExpired = Date.now() >= payload.exp * 1000;
          if (isExpired) {
            localStorage.removeItem('auth_token');
            localStorage.removeItem('refresh_token');
            localStorage.removeItem('auth_user');
            setToken(null);
            setUser(null);
            setIsLoading(false);
            return;
          }
        }

        setToken(storedToken);
        setUser(JSON.parse(storedUser));
      }
    } catch {
      localStorage.removeItem('auth_token');
      localStorage.removeItem('refresh_token');
      localStorage.removeItem('auth_user');
    } finally {
      setIsLoading(false);
    }

    // Listen for unauthorized events triggered by axios interceptor
    const handleUnauthorized = () => {
      localStorage.removeItem('refresh_token');
      setToken(null);
      setUser(null);
    };

    window.addEventListener('auth:unauthorized', handleUnauthorized);
    return () => window.removeEventListener('auth:unauthorized', handleUnauthorized);
  }, []);

  const handleAuthSuccess = useCallback((authData: AuthResponseDto) => {
    const role = normalizeUserRole(authData.role);
    const resolvedUser: User = {
      id: authData.userId,
      name: authData.name,
      email: authData.email,
      role,
      permissions: authData.permissions ?? (role === 'Instructor' || role === 'Admin' ? 15 : 0),
      tenantId: authData.tenantId,
      tenantSubdomain: authData.tenantSubdomain,
    };

    localStorage.setItem('auth_token', authData.token);
    if (authData.refreshToken) {
      localStorage.setItem('refresh_token', authData.refreshToken);
    }
    localStorage.setItem('auth_user', JSON.stringify(resolvedUser));
    setToken(authData.token);
    setUser(resolvedUser);
    return authData;
  }, []);

  const login = useCallback(
    async (dto: LoginRequestDto) => {
      const response = await apiClient.post<ApiResponse<AuthResponseDto>>('/auth/login', dto);
      if (!response.data.success || !response.data.data) {
        throw new Error(response.data.message || 'فشل تسجيل الدخول');
      }
      return handleAuthSuccess(response.data.data);
    },
    [handleAuthSuccess]
  );

  const registerTeacher = useCallback(
    async (dto: RegisterTeacherRequestDto) => {
      const response = await apiClient.post<ApiResponse<AuthResponseDto>>('/auth/register-teacher', dto);
      if (!response.data.success || !response.data.data) {
        throw new Error(response.data.message || 'فشل إنشاء حساب المعلم');
      }
      return handleAuthSuccess(response.data.data);
    },
    [handleAuthSuccess]
  );

  const registerStudent = useCallback(
    async (dto: RegisterStudentRequestDto) => {
      const response = await apiClient.post<ApiResponse<AuthResponseDto>>('/auth/register-student', dto);
      if (!response.data.success || !response.data.data) {
        throw new Error(response.data.message || 'فشل إنشاء حساب الطالب');
      }
      return handleAuthSuccess(response.data.data);
    },
    [handleAuthSuccess]
  );

  const updateUserName = useCallback((name: string) => {
    setUser((prev) => {
      if (!prev) return prev;
      const updated = { ...prev, name };
      localStorage.setItem('auth_user', JSON.stringify(updated));
      return updated;
    });
  }, []);

  const logout = useCallback(() => {
    // Revoke the refresh token server-side (best-effort); local session is
    // cleared regardless of the outcome.
    const storedRefreshToken = localStorage.getItem('refresh_token');
    if (storedRefreshToken) {
      authApi.logout(storedRefreshToken).catch(() => {
        // Ignore: the local session is cleared below either way.
      });
    }
    localStorage.removeItem('auth_token');
    localStorage.removeItem('refresh_token');
    localStorage.removeItem('auth_user');
    setToken(null);
    setUser(null);
  }, []);

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        isAuthenticated: !!token && !!user,
        isLoading,
        login,
        registerTeacher,
        registerStudent,
        updateUserName,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};
