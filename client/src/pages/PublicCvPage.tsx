import { ArrowLeft, Printer } from 'lucide-react';
import { useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import { CvTemplateRenderer } from '../components/cv/CvTemplates';
import { Button, Card } from '../components/ui/UiPrimitives';
import type { PublicCvResponse } from '../types/cv';

interface Props {
  slug: string;
  onBackHome: () => void;
}

export function PublicCvPage({ slug, onBackHome }: Props) {
  const [cv, setCv] = useState<PublicCvResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    setLoading(true);
    setError(null);
    api
      .getPublicCv(slug)
      .then(setCv)
      .catch((err) => setError(err instanceof ApiError ? err.message : 'CV not found.'))
      .finally(() => setLoading(false));
  }, [slug]);

  if (loading) {
    return <Card className="p-10 text-center text-sm text-[var(--ic-muted)]">Loading public CV...</Card>;
  }

  if (error || !cv) {
    return (
      <Card className="p-10 text-center space-y-4">
        <h2 className="text-lg font-bold">Public CV Unavailable</h2>
        <p className="text-sm text-[var(--ic-muted)]">{error || 'This CV does not exist or has been set to private.'}</p>
        <Button onClick={onBackHome}>
          <ArrowLeft className="h-4 w-4" /> Back to InnerCV
        </Button>
      </Card>
    );
  }

  return (
    <div className="max-w-4xl mx-auto space-y-4">
      <div className="no-print flex flex-wrap items-center justify-between gap-2">
        <Button variant="secondary" size="sm" onClick={onBackHome}>
          <ArrowLeft className="h-3.5 w-3.5" /> Build Your Own CV
        </Button>
        <Button size="sm" onClick={() => window.print()}>
          <Printer className="h-3.5 w-3.5" /> Print / Save as PDF
        </Button>
      </div>

      {/* Strictly renders ONLY public CV data — zero ratings or critiques exist in PublicCvResponse */}
      <CvTemplateRenderer cv={cv} />
    </div>
  );
}
