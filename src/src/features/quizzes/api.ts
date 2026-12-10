import { apiClient, ApiResponse } from '@/lib/api';
import {
  CreateQuizDto,
  QuizDetailDto,
  QuizSummaryItemDto,
  StartAttemptDto,
  StudentQuizSubmissionSummaryDto,
  SubmitQuizAnswersDto,
} from './types';

/** Mirrors the backend PagedResult<T> (camelCase JSON): one page plus totals. */
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export const quizzesApi = {
  getSubjectQuizzes: async (
    subjectId: string,
    page?: number,
    pageSize?: number
  ): Promise<PagedResult<QuizSummaryItemDto>> => {
    const res = await apiClient.get<ApiResponse<PagedResult<QuizSummaryItemDto>>>(
      `/subjects/${subjectId}/quizzes`,
      { params: { ...(page ? { page } : {}), ...(pageSize ? { pageSize } : {}) } }
    );
    return res.data.data!;
  },

  createQuiz: async (subjectId: string, dto: CreateQuizDto): Promise<QuizDetailDto> => {
    const res = await apiClient.post<ApiResponse<QuizDetailDto>>(
      `/subjects/${subjectId}/quizzes`,
      dto
    );
    return res.data.data!;
  },

  getQuizDetail: async (quizId: string): Promise<QuizDetailDto> => {
    const res = await apiClient.get<ApiResponse<QuizDetailDto>>(`/quizzes/${quizId}`);
    return res.data.data!;
  },

  deleteQuiz: async (quizId: string): Promise<void> => {
    await apiClient.delete(`/quizzes/${quizId}`);
  },

  submitAnswers: async (
    quizId: string,
    dto: SubmitQuizAnswersDto
  ): Promise<StudentQuizSubmissionSummaryDto> => {
    const res = await apiClient.post<ApiResponse<StudentQuizSubmissionSummaryDto>>(
      `/quizzes/${quizId}/submit-answers`,
      dto
    );
    return res.data.data!;
  },

  startAttempt: async (quizId: string): Promise<StartAttemptDto> => {
    const res = await apiClient.post<ApiResponse<StartAttemptDto>>(
      `/quizzes/${quizId}/start-attempt`
    );
    return res.data.data!;
  },
};
