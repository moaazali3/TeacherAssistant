import React, { useCallback, useEffect, useState } from 'react';
import { PageLayout } from '@/components/ui/PageLayout';
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from '@/components/ui/Card';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { Badge } from '@/components/ui/Badge';
import { SkeletonRow } from '@/components/ui/Skeleton';
import { useToast } from '@/components/ui/Toast';
import { getApiErrorMessage } from '@/lib/api';
import { formatDateArabic } from '@/lib/date';
import { authApi, UserProfileDto } from '../api';
import { useAuth } from '../useAuth';
import { Gender } from '../types';
import { PasswordRequirementsChecklist } from '../components/PasswordRequirementsChecklist';
import { UserCircle2, Save, KeyRound, Lock, Phone, PhoneCall, Calendar } from 'lucide-react';

function normalizeGender(val: Gender | number | null | undefined): Gender | '' {
  if (val === 'Male' || val === 1) return 'Male';
  if (val === 'Female' || val === 2) return 'Female';
  return '';
}

export const ProfilePage: React.FC = () => {
  const { user, updateUserName } = useAuth();
  const { success, error: toastError } = useToast();

  const [profile, setProfile] = useState<UserProfileDto | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // Profile fields
  const [name, setName] = useState('');
  const [phoneNumber, setPhoneNumber] = useState('');
  const [parentPhoneNumber, setParentPhoneNumber] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('');
  const [gender, setGender] = useState<Gender | ''>('');
  const [isSavingProfile, setIsSavingProfile] = useState(false);

  // Change password fields
  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [isSavingPassword, setIsSavingPassword] = useState(false);

  const loadProfile = useCallback(async () => {
    try {
      setIsLoading(true);
      setLoadError(null);
      const data = await authApi.getMe();
      setProfile(data);
      setName(data.name || '');
      setPhoneNumber(data.phoneNumber || '');
      setParentPhoneNumber(data.parentPhoneNumber || '');
      setDateOfBirth(data.dateOfBirth ? data.dateOfBirth.slice(0, 10) : '');
      setGender(normalizeGender(data.gender));
    } catch (err) {
      setLoadError(getApiErrorMessage(err, 'تعذر تحميل بيانات الملف الشخصي'));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadProfile();
  }, [loadProfile]);

  const handleSaveProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) {
      toastError('الاسم مطلوب');
      return;
    }
    try {
      setIsSavingProfile(true);
      const updated = await authApi.updateMe({
        name: name.trim(),
        phoneNumber: phoneNumber.trim() || null,
        parentPhoneNumber: parentPhoneNumber.trim() || null,
        dateOfBirth: dateOfBirth || null,
        gender: gender || null,
      });
      setProfile(updated);
      updateUserName(updated.name);
      success('تم تحديث بيانات الملف الشخصي بنجاح.');
    } catch (err) {
      toastError(getApiErrorMessage(err, 'تعذر حفظ التعديلات'));
    } finally {
      setIsSavingProfile(false);
    }
  };

  const handleChangePassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!currentPassword) {
      toastError('أدخل كلمة المرور الحالية');
      return;
    }
    if (newPassword !== confirmPassword) {
      toastError('كلمتا المرور الجديدة غير متطابقتين');
      return;
    }
    try {
      setIsSavingPassword(true);
      await authApi.changePassword({ currentPassword, newPassword });
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      success('تم تغيير كلمة المرور بنجاح.');
    } catch (err) {
      toastError(getApiErrorMessage(err, 'تعذر تغيير كلمة المرور'));
    } finally {
      setIsSavingPassword(false);
    }
  };

  const isStudent = user?.role === 'Student';

  return (
    <PageLayout
      title="الملف الشخصي والأمان"
      description="عرض وتحديث بياناتك الشخصية وتغيير كلمة المرور."
      isLoading={isLoading}
      skeleton={
        <div className="space-y-4">
          <SkeletonRow />
          <SkeletonRow />
        </div>
      }
      error={loadError}
      onRetry={loadProfile}
    >
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 text-start">
        {/* Profile Details Card */}
        <Card className="border-border shadow-xs">
          <CardHeader>
            <div className="flex items-center justify-between gap-2">
              <div className="flex items-center gap-2.5">
                <div className="w-10 h-10 rounded-xl bg-primary-light text-primary flex items-center justify-center">
                  <UserCircle2 className="w-5 h-5" />
                </div>
                <div>
                  <CardTitle className="text-lg">البيانات الشخصية</CardTitle>
                  <CardDescription>{profile?.email}</CardDescription>
                </div>
              </div>
              {profile?.createdAt && (
                <Badge variant="neutral" size="sm">
                  منضم منذ {formatDateArabic(profile.createdAt)}
                </Badge>
              )}
            </div>
          </CardHeader>

          <CardContent>
            <form onSubmit={handleSaveProfile} className="space-y-4">
              <Input
                label="الاسم الكامل"
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
              />

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <Input
                  label={isStudent ? 'رقم هاتف الطالب' : 'رقم الهاتف (اختياري)'}
                  value={phoneNumber}
                  onChange={(e) => setPhoneNumber(e.target.value)}
                  placeholder="01012345678"
                  dir="ltr"
                  startAdornment={<Phone className="w-4 h-4 text-text-subtle" />}
                />

                {isStudent && (
                  <Input
                    label="رقم هاتف ولي الأمر"
                    value={parentPhoneNumber}
                    onChange={(e) => setParentPhoneNumber(e.target.value)}
                    placeholder="01112345678"
                    dir="ltr"
                    startAdornment={<PhoneCall className="w-4 h-4 text-text-subtle" />}
                  />
                )}
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <Input
                  label="تاريخ الميلاد (اختياري)"
                  type="date"
                  value={dateOfBirth}
                  onChange={(e) => setDateOfBirth(e.target.value)}
                  startAdornment={<Calendar className="w-4 h-4 text-text-subtle" />}
                />

                <div>
                  <label className="block text-sm font-medium text-text-main mb-1.5">النوع</label>
                  <select
                    value={gender}
                    onChange={(e) => setGender(e.target.value as Gender | '')}
                    className="w-full px-3.5 py-2.5 text-sm rounded-xl border border-border bg-surface text-text-main focus:outline-none focus:ring-2 focus:ring-primary/20 focus:border-primary"
                  >
                    <option value="">غير محدد</option>
                    <option value="Male">ذكر</option>
                    <option value="Female">أنثى</option>
                  </select>
                </div>
              </div>

              <div className="pt-2">
                <Button
                  type="submit"
                  variant="primary"
                  isLoading={isSavingProfile}
                  disabled={isSavingProfile}
                  startIcon={<Save className="w-4 h-4" />}
                  className="font-bold"
                >
                  حفظ البيانات
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>

        {/* Change Password Card */}
        <Card className="border-border shadow-xs">
          <CardHeader>
            <div className="flex items-center gap-2.5">
              <div className="w-10 h-10 rounded-xl bg-amber-100 text-amber-700 flex items-center justify-center">
                <KeyRound className="w-5 h-5" />
              </div>
              <div>
                <CardTitle className="text-lg">تغيير كلمة المرور</CardTitle>
                <CardDescription>تحديث كلمة المرور الحالية لحماية حسابك.</CardDescription>
              </div>
            </div>
          </CardHeader>

          <CardContent>
            <form onSubmit={handleChangePassword} className="space-y-4">
              <Input
                label="كلمة المرور الحالية"
                type="password"
                required
                value={currentPassword}
                onChange={(e) => setCurrentPassword(e.target.value)}
                placeholder="أدخل كلمة المرور الحالية"
                startAdornment={<Lock className="w-4 h-4 text-text-subtle" />}
              />

              <div>
                <Input
                  label="كلمة المرور الجديدة"
                  type="password"
                  required
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  placeholder="أدخل كلمة مرور قوية"
                  startAdornment={<Lock className="w-4 h-4 text-text-subtle" />}
                />
                <PasswordRequirementsChecklist password={newPassword} />
              </div>

              <Input
                label="تأكيد كلمة المرور الجديدة"
                type="password"
                required
                value={confirmPassword}
                onChange={(e) => setConfirmPassword(e.target.value)}
                placeholder="أعد كتابة كلمة المرور الجديدة"
                startAdornment={<Lock className="w-4 h-4 text-text-subtle" />}
              />

              <div className="pt-2">
                <Button
                  type="submit"
                  variant="secondary"
                  isLoading={isSavingPassword}
                  disabled={isSavingPassword}
                  startIcon={<KeyRound className="w-4 h-4" />}
                  className="font-bold"
                >
                  تحديث كلمة المرور
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      </div>
    </PageLayout>
  );
};
