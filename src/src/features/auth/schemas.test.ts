
import { describe, it, expect } from 'vitest';
import { registerStudentSchema } from './schemas';

const validStudentData = {
  name: 'Ahmed Mohamed',
  email: 'ahmed@example.com',
  password: 'Password123',
  confirmPassword: 'Password123',
  dateOfBirth: '2010-05-15',
  gender: 'Male' as const,
  phoneNumber: '01012345678',
  parentPhoneNumber: '01098765432',
  joinCode: 'ABC12345',
};

function validateDate(date: string) {
  return registerStudentSchema.safeParse({
    ...validStudentData,
    dateOfBirth: date,
  });
}

describe('Student date of birth validation', () => {
  it('rejects an impossible leap date', () => {
    expect(validateDate('2023-02-29').success).toBe(false);
  });

  it('accepts a valid leap date', () => {
    expect(validateDate('2020-02-29').success).toBe(true);
  });

  it('rejects an invalid month', () => {
    expect(validateDate('2026-13-01').success).toBe(false);
  });

  it('rejects day zero', () => {
    expect(validateDate('2026-02-00').success).toBe(false);
  });

  it('rejects an invalid date format', () => {
    expect(validateDate('29-02-2024').success).toBe(false);
  });

  it('rejects dates before 1950', () => {
    expect(validateDate('1949-12-31').success).toBe(false);
  });

  it('rejects empty dates', () => {
    expect(validateDate('').success).toBe(false);
  });
});
