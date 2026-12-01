import { apiClient, ApiResponse } from '@/lib/api';

export interface AdminTenantItemDto {
  id: string;
  name: string;
  subdomain: string;
  isActive: boolean;
  createdAt: string;
  teacherName: string;
  teacherEmail: string;
  studentsCount: number;
  subjectsCount: number;
}

export interface AdminOverviewDto {
  totalTenants: number;
  activeTenants: number;
  totalStudents: number;
  totalSubjects: number;
  totalQuizzes: number;
  tenants: AdminTenantItemDto[];
}

export const adminApi = {
  async getOverview(): Promise<AdminOverviewDto> {
    const res = await apiClient.get<ApiResponse<AdminOverviewDto>>('/admin/overview');
    if (!res.data.success || !res.data.data) {
      throw new Error(res.data.message || 'تعذر تحميل بيانات لوحة الإدارة');
    }
    return res.data.data;
  },

  async toggleTenantStatus(tenantId: string, isActive: boolean): Promise<AdminTenantItemDto> {
    const res = await apiClient.put<ApiResponse<AdminTenantItemDto>>(
      `/admin/tenants/${tenantId}/status`,
      { isActive }
    );
    if (!res.data.success || !res.data.data) {
      throw new Error(res.data.message || 'تعذر تغيير حالة المنصة');
    }
    return res.data.data;
  },
};
