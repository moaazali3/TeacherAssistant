/**
 * User roles defined by the backend (UserRole enum)
 * 1 = Instructor, 2 = Student, 3 = Admin, 4 = Assistant
 */
export type UserRole = 'Instructor' | 'Student' | 'Admin' | 'Assistant';

export const ASSISTANT_PERMISSIONS = {
  NONE: 0,
  VIEW_STUDENT_PROGRESS: 1,
  MANAGE_GROUPS: 2,
  MANAGE_CONTENT: 4,
  MANAGE_ASSESSMENTS: 8,
  ALL: 15,
} as const;

export type Gender = 'Male' | 'Female';

/**
 * Normalizes backend role representation (number or string) to UserRole.
 */
export function normalizeUserRole(role: UserRole | number | string | undefined | null): UserRole {
  if (role === 1 || role === '1' || role === 'Instructor') return 'Instructor';
  if (role === 2 || role === '2' || role === 'Student') return 'Student';
  if (role === 3 || role === '3' || role === 'Admin') return 'Admin';
  if (role === 4 || role === '4' || role === 'Assistant') return 'Assistant';
  return 'Student';
}

export function isStaffRole(role: UserRole | number | string | undefined | null): boolean {
  const normalized = normalizeUserRole(role);
  return normalized === 'Instructor' || normalized === 'Admin' || normalized === 'Assistant';
}

export interface User {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  permissions?: number;
  tenantId?: string | null;
  tenantSubdomain?: string | null;
}

export function hasStaffPermission(user: User | null | undefined, permission: number): boolean {
  if (!user) return false;
  if (user.role === 'Instructor' || user.role === 'Admin') return true;
  if (user.role === 'Assistant') {
    return ((user.permissions ?? 0) & permission) === permission;
  }
  return false;
}

export function hasAnyStaffPermission(user: User | null | undefined, permissions: number[]): boolean {
  return permissions.some((p) => hasStaffPermission(user, p));
}

export interface AuthResponseDto {
  userId: string;
  name: string;
  email: string;
  role: UserRole | number;
  permissions?: number;
  tenantId?: string | null;
  tenantSubdomain?: string | null;
  token: string;
  expiresAt: string;
  refreshToken?: string;
  refreshTokenExpiresAt?: string;
}

export interface LoginRequestDto {
  email: string;
  password: string;
}

export interface RegisterTeacherRequestDto {
  name: string;
  email: string;
  password: string;
  subdomain: string;
  tenantName?: string;
  logoUrl?: string;
  primaryColor?: string;
  bio?: string;
}

export interface RegisterStudentRequestDto {
  name: string;
  email: string;
  password: string;
  phoneNumber: string;
  parentPhoneNumber: string;
  dateOfBirth: string;
  gender: Gender;
  joinCode: string;
}
