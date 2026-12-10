import { apiClient, ApiResponse } from '@/lib/api';
import { StudentProgressDto, StudentSummaryDto } from './types';

/** Mirrors the backend PagedResult<T> (camelCase JSON): one page plus totals. */
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export const studentsApi = {
  getStudents: async (
    search?: string,
    page?: number,
    pageSize?: number
  ): Promise<PagedResult<StudentSummaryDto>> => {
    const res = await apiClient.get<ApiResponse<PagedResult<StudentSummaryDto>>>('/students', {
      params: { ...(search ? { search } : {}), ...(page ? { page } : {}), ...(pageSize ? { pageSize } : {}) },
    });
    return res.data.data!;
  },

  getStudentProgress: async (studentId: string): Promise<StudentProgressDto> => {
    const res = await apiClient.get<ApiResponse<StudentProgressDto>>(
      `/students/${studentId}/progress`
    );
    return res.data.data!;
  },
};
