import { Copy, ExternalLink, EyeOff, FileText, Pencil, Plus, Trash2 } from 'lucide-react';
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import { Badge, Button, Card } from '../components/ui/UiPrimitives';
import type { CvListItemResponse, OwnerCvDetailResponse } from '../types/cv';

interface Props {
  onOpenCv: (cv: OwnerCvDetailResponse) => void;
  onCreateNew: () => void;
  onNavigatePublic: (slug: string) => void;
  notify: (msg: string, type?: 'success' | 'error') => void;
}

export function DashboardPage({ onOpenCv, onCreateNew, onNavigatePublic, notify }: Props) {
  const [items, setItems] = useState<CvListItemResponse[]>([]);
  const [loading, setLoading] = useState(true);

  const load = async () => {
    setLoading(true);
    try {
      setItems(await api.getMyCvs());
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to load CVs.', 'error');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const handleOpen = async (id: string) => {
    try {
      const detail = await api.getCvById(id);
      onOpenCv(detail);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to open CV.', 'error');
    }
  };

  const handleDelete = async (id: string) => {
    try {
      await api.deleteCv(id);
      setItems((prev) => prev.filter((c) => c.id !== id));
      notify('CV deleted.');
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to delete CV.', 'error');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold">My CVs</h1>
          <p className="text-sm text-[var(--ic-muted)]">
            Manage your online CVs and review your private scores (ratings are never shown publicly).
          </p>
        </div>
        <Button onClick={onCreateNew}>
          <Plus className="h-4 w-4" /> New LinkedIn CV
        </Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-[var(--ic-muted)]">Loading your CVs...</Card>
      ) : items.length === 0 ? (
        <Card className="p-10 text-center space-y-3">
          <FileText className="h-10 w-10 mx-auto text-[var(--ic-muted)]" />
          <h2 className="text-base font-bold">No saved CVs yet</h2>
          <p className="text-xs text-[var(--ic-muted)]">
            Import a LinkedIn profile link in the Studio to build your first CV and unlock your private rating.
          </p>
          <Button onClick={onCreateNew}>Go to Studio</Button>
        </Card>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {items.map((cv) => (
            <Card key={cv.id} className="p-5 flex flex-col justify-between gap-4">
              <div className="space-y-2">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <h3 className="font-bold text-base">{cv.title}</h3>
                    <p className="text-xs text-[var(--ic-muted)]">{cv.fullName} · {cv.headline}</p>
                  </div>
                  {cv.privateOverallScore != null && (
                    <Badge tone={cv.privateOverallScore >= 80 ? 'success' : cv.privateOverallScore >= 65 ? 'primary' : 'warning'}>
                      <EyeOff className="h-3 w-3" /> {cv.privateOverallScore}/100 ({cv.privateGrade})
                    </Badge>
                  )}
                </div>
                <div className="flex flex-wrap items-center gap-2 text-xs">
                  <Badge tone="neutral">{cv.templateKey}</Badge>
                  <Badge tone={cv.isPublic ? 'success' : 'neutral'}>
                    {cv.isPublic ? 'Public Link Active' : 'Private Draft'}
                  </Badge>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2 pt-3 border-t border-[var(--ic-border)]">
                <Button size="sm" onClick={() => handleOpen(cv.id)}>
                  <Pencil className="h-3.5 w-3.5" /> Edit & Private Coach
                </Button>
                {cv.isPublic && (
                  <>
                    <Button
                      size="sm"
                      variant="secondary"
                      onClick={() => {
                        navigator.clipboard.writeText(`${window.location.origin}/cv/${cv.publicSlug}`);
                        notify('Public CV link copied!');
                      }}
                    >
                      <Copy className="h-3.5 w-3.5" /> Copy Link
                    </Button>
                    <Button size="sm" variant="secondary" onClick={() => onNavigatePublic(cv.publicSlug)}>
                      <ExternalLink className="h-3.5 w-3.5" /> View
                    </Button>
                  </>
                )}
                <Button size="sm" variant="ghost" onClick={() => handleDelete(cv.id)} className="ml-auto text-rose-600">
                  <Trash2 className="h-3.5 w-3.5" />
                </Button>
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
