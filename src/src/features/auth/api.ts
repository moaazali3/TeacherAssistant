import { apiClient, ApiResponse } from '@/lib/api';
import { AuthResponseDto, Gender, UserRole } from './types';

export interface UserProfileDto {
  id: string;
  name: string;
  email: string;
  role: UserRole | number;
  phoneNumber?: string | null;
  parentPhoneNumber?: string | null;
  dateOfBirth?: string | null;
  gender?: Gender | number | null;
  createdAt: string;
}

export interface UpdateProfileDto {
  name: string;
  phoneNumber?: string | null;
  parentPhoneNumber?: string | null;
  dateOfBirth?: string | null;
  gender?: Gender | null;
}

export interface ChangePasswordDto {
  currentPassword: string;
  newPassword: string;
}

export const authApi = {
  /** Exchanges a refresh token for a new access + refresh token pair (rotation). */
  async refreshToken(refreshToken: string): Promise<AuthResponseDto> {
    const res = await apiClient.post<ApiResponse<AuthResponseDto>>('/auth/refresh', {
      refreshToken,
    });
    if (!res.data.success || !res.data.data) {
      throw new Error(res.data.message || 'تعذر تجديد الجلسة');
    }
    return res.data.data;
  },

  /** Revokes the refresh token server-side. Best-effort: callers clear local state regardless. */
  async logout(refreshToken: string): Promise<void> {
    await apiClient.post<ApiResponse<string>>('/auth/logout', { refreshToken });
  },

  async requestPasswordReset(email: string): Promise<string> {
    const res = await apiClient.post<ApiResponse<string>>('/auth/request-password-reset', { email });
    if (!res.data.success) {
      throw new Error(res.data.message || 'تعذر إرسال طلب إعادة تعيين كلمة المرور');
    }
    return res.data.message;
  },

  async changePassword(dto: ChangePasswordDto): Promise<string> {
    const res = await apiClient.post<ApiResponse<string>>('/auth/change-password', dto);
    if (!res.data.success) {
      throw new Error(res.data.message || 'تعذر تغيير كلمة المرور');
    }
    return res.data.message;
  },

  async getMe(): Promise<UserProfileDto> {
    const res = await apiClient.get<ApiResponse<UserProfileDto>>('/auth/me');
    if (!res.data.success || !res.data.data) {
      throw new Error(res.data.message || 'تعذر تحميل الملف الشخصي');
    }
    return res.data.data;
  },

  async updateMe(dto: UpdateProfileDto): Promise<UserProfileDto> {
    const res = await apiClient.put<ApiResponse<UserProfileDto>>('/auth/me', dto);
    if (!res.data.success || !res.data.data) {
      throw new Error(res.data.message || 'تعذر تحديث الملف الشخصي');
    }
    return res.data.data;
  },
};
