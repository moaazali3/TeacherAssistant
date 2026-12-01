import React, { useCallback, useEffect, useState } from 'react';
import { PageLayout } from '@/components/ui/PageLayout';
import { Card, CardContent } from '@/components/ui/Card';
import { Button } from '@/components/ui/Button';
import { Badge } from '@/components/ui/Badge';
import { EmptyState } from '@/components/ui/EmptyState';
import { SkeletonRow } from '@/components/ui/Skeleton';
import { useToast } from '@/components/ui/Toast';
import { buildTenantFullUrl } from '@/lib/tenant';
import { getApiErrorMessage } from '@/lib/api';
import { formatDateArabic } from '@/lib/date';
import { adminApi, AdminOverviewDto, AdminTenantItemDto } from '../api';
import {
  Building2,
  Users,
  BookOpen,
  ClipboardCheck,
  Search,
  Power,
  ExternalLink,
  CheckCircle2,
  Ban,
} from 'lucide-react';

export const AdminDashboardPage: React.FC = () => {
  const { success, error: toastError } = useToast();
  const [overview, setOverview] = useState<AdminOverviewDto | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [togglingId, setTogglingId] = useState<string | null>(null);

  const loadOverview = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      const data = await adminApi.getOverview();
      setOverview(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'تعذر تحميل لوحة تحكم الأدمن'));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadOverview();
  }, [loadOverview]);

  const handleToggleStatus = async (tenant: AdminTenantItemDto) => {
    try {
      setTogglingId(tenant.id);
      const updated = await adminApi.toggleTenantStatus(tenant.id, !tenant.isActive);
      setOverview((prev) => {
        if (!prev) return prev;
        const nextTenants = prev.tenants.map((t) => (t.id === updated.id ? updated : t));
        return {
          ...prev,
          activeTenants: nextTenants.filter((t) => t.isActive).length,
          tenants: nextTenants,
        };
      });
      success(updated.isActive ? `تم تفعيل منصة «${updated.name}»` : `تم إيقاف منصة «${updated.name}» مؤقتاً`);
    } catch (err) {
      toastError(getApiErrorMessage(err, 'تعذر تحديث حالة المنصة'));
    } finally {
      setTogglingId(null);
    }
  };

  const tenants = overview?.tenants || [];
  const filteredTenants = tenants.filter((t) => {
    const q = searchQuery.trim().toLowerCase();
    if (!q) return true;
    return (
      t.name.toLowerCase().includes(q) ||
      t.subdomain.toLowerCase().includes(q) ||
      t.teacherName.toLowerCase().includes(q) ||
      t.teacherEmail.toLowerCase().includes(q)
    );
  });

  return (
    <PageLayout
      title="لوحة إدارة المنصة (Platform Admin)"
      description="مراقبة جميع منصات المعلمين وإحصائيات الاستخدام وتفعيل أو إيقاف أي منصة."
      isLoading={isLoading}
      skeleton={
        <div className="space-y-3">
          <SkeletonRow />
          <SkeletonRow />
          <SkeletonRow />
        </div>
      }
      error={error}
      onRetry={loadOverview}
    >
      <div className="space-y-6 text-start">
        {/* KPIs */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <Card className="border-border">
            <CardContent className="pt-5 flex items-center justify-between">
              <div>
                <p className="text-xs font-medium text-text-muted">إجمالي المنصات</p>
                <p className="text-2xl font-black text-text-main font-heading mt-1">
                  {overview?.totalTenants ?? 0}
                </p>
                <p className="text-[11px] text-emerald-700 font-semibold mt-0.5">
                  {overview?.activeTenants ?? 0} نشطة
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-primary-light text-primary flex items-center justify-center">
                <Building2 className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="border-border">
            <CardContent className="pt-5 flex items-center justify-between">
              <div>
                <p className="text-xs font-medium text-text-muted">إجمالي الطلاب</p>
                <p className="text-2xl font-black text-text-main font-heading mt-1">
                  {overview?.totalStudents ?? 0}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-emerald-100 text-emerald-700 flex items-center justify-center">
                <Users className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="border-border">
            <CardContent className="pt-5 flex items-center justify-between">
              <div>
                <p className="text-xs font-medium text-text-muted">إجمالي المواد</p>
                <p className="text-2xl font-black text-text-main font-heading mt-1">
                  {overview?.totalSubjects ?? 0}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-amber-100 text-amber-700 flex items-center justify-center">
                <BookOpen className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>

          <Card className="border-border">
            <CardContent className="pt-5 flex items-center justify-between">
              <div>
                <p className="text-xs font-medium text-text-muted">إجمالي الاختبارات</p>
                <p className="text-2xl font-black text-text-main font-heading mt-1">
                  {overview?.totalQuizzes ?? 0}
                </p>
              </div>
              <div className="w-10 h-10 rounded-xl bg-purple-100 text-purple-700 flex items-center justify-center">
                <ClipboardCheck className="w-5 h-5" />
              </div>
            </CardContent>
          </Card>
        </div>

        {/* Search */}
        <div className="relative">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="ابحث باسم المنصة أو الرابط الفرعي (slug) أو اسم المعلم..."
            className="w-full ps-10 pe-4 py-3 text-sm rounded-xl border border-border bg-surface text-text-main placeholder:text-text-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
          />
          <Search className="w-4 h-4 text-text-muted absolute start-3.5 top-1/2 -translate-y-1/2" />
        </div>

        {/* Tenants Table */}
        {filteredTenants.length === 0 ? (
          <EmptyState
            icon={<Building2 className="w-10 h-10 text-text-muted" />}
            title="لا توجد منصات مطابقة"
            description="جرّب البحث بكلمة مختلفة."
          />
        ) : (
          <div className="bg-surface border border-border rounded-2xl overflow-hidden shadow-xs">
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-start">
                <thead className="bg-surface-subtle text-text-muted text-xs border-b border-border">
                  <tr>
                    <th className="py-3 px-4 font-semibold text-start">المنصة</th>
                    <th className="py-3 px-4 font-semibold text-start">المعلم</th>
                    <th className="py-3 px-4 font-semibold text-start">المحتوى والطلاب</th>
                    <th className="py-3 px-4 font-semibold text-start">الحالة</th>
                    <th className="py-3 px-4 font-semibold text-end">الإجراءات</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border/60">
                  {filteredTenants.map((tenant) => (
                    <tr key={tenant.id} className="hover:bg-surface-hover/50 transition-colors">
                      <td className="py-3.5 px-4">
                        <p className="font-bold text-text-main">{tenant.name}</p>
                        <div className="flex items-center gap-2 text-xs text-text-muted mt-0.5">
                          <span dir="ltr" className="font-mono text-primary font-semibold">
                            /{tenant.subdomain}
                          </span>
                          <span>•</span>
                          <span>{formatDateArabic(tenant.createdAt)}</span>
                        </div>
                      </td>

                      <td className="py-3.5 px-4 text-xs">
                        <p className="font-semibold text-text-main">{tenant.teacherName || '—'}</p>
                        <p className="font-mono text-text-muted">{tenant.teacherEmail || '—'}</p>
                      </td>

                      <td className="py-3.5 px-4 text-xs">
                        <div className="flex items-center gap-2">
                          <Badge variant="neutral" size="sm">
                            {tenant.subjectsCount} مادة
                          </Badge>
                          <Badge variant="neutral" size="sm">
                            {tenant.studentsCount} طالب
                          </Badge>
                        </div>
                      </td>

                      <td className="py-3.5 px-4">
                        {tenant.isActive ? (
                          <Badge variant="success" size="sm" className="gap-1">
                            <CheckCircle2 className="w-3 h-3" />
                            <span>نشطة</span>
                          </Badge>
                        ) : (
                          <Badge variant="danger" size="sm" className="gap-1">
                            <Ban className="w-3 h-3" />
                            <span>موقوفة</span>
                          </Badge>
                        )}
                      </td>

                      <td className="py-3.5 px-4 text-end">
                        <div className="flex items-center justify-end gap-2">
                          <a
                            href={buildTenantFullUrl(tenant.subdomain, '/')}
                            target="_blank"
                            rel="noopener noreferrer"
                          >
                            <Button
                              type="button"
                              variant="outline"
                              size="sm"
                              startIcon={<ExternalLink className="w-3.5 h-3.5" />}
                            >
                              زيارة
                            </Button>
                          </a>

                          <Button
                            type="button"
                            variant={tenant.isActive ? 'danger' : 'primary'}
                            size="sm"
                            isLoading={togglingId === tenant.id}
                            disabled={togglingId === tenant.id}
                            onClick={() => handleToggleStatus(tenant)}
                            startIcon={<Power className="w-3.5 h-3.5" />}
                          >
                            {tenant.isActive ? 'إيقاف' : 'تفعيل'}
                          </Button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </PageLayout>
  );
};
