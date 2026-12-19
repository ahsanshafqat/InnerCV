import {
  Check,
  Copy,
  ExternalLink,
  Eye,
  EyeOff,
  FileText,
  FileUp,
  HelpCircle,
  Linkedin,
  Pencil,
  Printer,
  Save,
  Sparkles,
} from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../api/client';
import { CvEditorForm } from '../components/cv/CvEditorForm';
import { CvTemplateRenderer } from '../components/cv/CvTemplates';
import { LinkedInPdfHelpModal } from '../components/cv/LinkedInPdfHelpModal';
import { PhotoUploadModal } from '../components/cv/PhotoUploadModal';
import { PrivateRatingPanel } from '../components/cv/PrivateRatingPanel';
import { Badge, Button, Card } from '../components/ui/UiPrimitives';
import { useAuth } from '../context/AuthContext';
import type {
  CvTemplate,
  OwnerCvDetailResponse,
  PrivateEvaluationResponse,
  UpsertCvRequest,
} from '../types/cv';

interface Props {
  templates: CvTemplate[];
  loadedCv: OwnerCvDetailResponse | null;
  onSaved: (cv: OwnerCvDetailResponse) => void;
  onRequireAuth: () => void;
  onNavigatePublic: (slug: string) => void;
  notify: (msg: string, type?: 'success' | 'error') => void;
}

export function StudioPage({
  templates,
  loadedCv,
  onSaved,
  onRequireAuth,
  onNavigatePublic,
  notify,
}: Props) {
  const { user } = useAuth();
  const [linkedInUrl, setLinkedInUrl] = useState('');
  const [showPasteBox, setShowPasteBox] = useState(false);
  const [rawProfileText, setRawProfileText] = useState('');
  const [importing, setImporting] = useState(false);
  const [saving, setSaving] = useState(false);
  const [evaluating, setEvaluating] = useState(false);
  const [fixing, setFixing] = useState(false);
  const [undoStack, setUndoStack] = useState<Array<{ draft: UpsertCvRequest; evaluation: PrivateEvaluationResponse }>>([]);
  const [importNote, setImportNote] = useState<string | null>(null);
  const [importSourceMode, setImportSourceMode] = useState<string | null>(null);
  const [showPdfHelp, setShowPdfHelp] = useState(false);
  const [showPhotoModal, setShowPhotoModal] = useState(false);
  const [savingPhoto, setSavingPhoto] = useState(false);
  const [copied, setCopied] = useState(false);
  const pdfInputRef = useRef<HTMLInputElement | null>(null);

  const [savedId, setSavedId] = useState<string | null>(null);
  const [publicSlug, setPublicSlug] = useState<string | null>(null);
  const [draft, setDraft] = useState<UpsertCvRequest | null>(null);
  const [evaluation, setEvaluation] = useState<PrivateEvaluationResponse | null>(null);
  const [activeTab, setActiveTab] = useState<'preview' | 'rating' | 'edit'>('preview');

  useEffect(() => {
    if (loadedCv) {
      setSavedId(loadedCv.id);
      setPublicSlug(loadedCv.publicSlug);
      setLinkedInUrl(loadedCv.linkedInUrl || '');
      setDraft({
        title: loadedCv.title,
        templateKey: loadedCv.templateKey,
        isPublic: loadedCv.isPublic,
        linkedInUrl: loadedCv.linkedInUrl,
        fullName: loadedCv.fullName,
        headline: loadedCv.headline,
        email: loadedCv.email,
        phone: loadedCv.phone,
        location: loadedCv.location,
        websiteUrl: loadedCv.websiteUrl,
        photoUrl: loadedCv.photoUrl ?? null,
        summary: loadedCv.summary,
        profileData: loadedCv.profileData,
      });
      setEvaluation(loadedCv.privateEvaluation);
      setImportNote(null);
    }
  }, [loadedCv]);

  const handleImport = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!linkedInUrl.trim()) return;
    setImporting(true);
    try {
      const res = await api.importLinkedIn({
        linkedInUrl,
        rawProfileText: rawProfileText.trim() || undefined,
        templateKey: draft?.templateKey ?? templates.find((t) => t.isDefault)?.key ?? 'executive-classic',
        saveToAccount: false,
      });
      setSavedId(res.savedCvId ?? null);
      setPublicSlug(res.publicSlug ?? null);
      setDraft(res.draftCv);
      setEvaluation(res.privateEvaluation);
      setUndoStack([]);
      setImportNote(res.importNote ?? null);
      setImportSourceMode(res.sourceMode);
      setActiveTab('preview');
      if (res.sourceMode === 'LinkedInAuthwall') {
        setShowPasteBox(true);
        notify('LinkedIn hid this profile from public fetch — upload your LinkedIn PDF or paste profile text.', 'error');
      } else {
        notify('Real LinkedIn profile imported with private rating!');
      }
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to import LinkedIn profile.', 'error');
    } finally {
      setImporting(false);
    }
  };

  const handlePdfUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;
    setImporting(true);
    try {
      const res = await api.importLinkedInPdf(
        file,
        linkedInUrl.trim() || undefined,
        draft?.templateKey ?? templates.find((t) => t.isDefault)?.key ?? 'executive-classic'
      );
      setSavedId(null);
      setPublicSlug(null);
      setDraft(res.draftCv);
      setEvaluation(res.privateEvaluation);
      setUndoStack([]);
      setImportNote(res.importNote ?? null);
      setImportSourceMode(res.sourceMode);
      setActiveTab('preview');
      notify('LinkedIn PDF imported! Every section extracted with private rating.');
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to parse LinkedIn PDF.', 'error');
    } finally {
      setImporting(false);
    }
  };

  const handleEvaluateDraft = async () => {
    if (!draft) return;
    setEvaluating(true);
    try {
      const nextEval = await api.evaluateDraft(draft);
      setEvaluation(nextEval);
      notify(`Updated private CV score: ${nextEval.overallScore}/100 (Grade ${nextEval.grade})`);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Could not re-evaluate CV.', 'error');
    } finally {
      setEvaluating(false);
    }
  };

  const handleAutoFix = async (fixCode?: string) => {
    if (!draft || !evaluation) return;
    setFixing(true);
    try {
      const res = await api.autoFixDraft(draft, fixCode);
      if (res.appliedChanges.length === 0) {
        notify('Nothing left to auto-fix for this item.');
        return;
      }
      setUndoStack((prev) => [...prev.slice(-9), { draft, evaluation }]);
      setDraft(res.updatedDraft);
      setEvaluation(res.updatedEvaluation);
      const delta = res.scoreAfter - res.scoreBefore;
      notify(
        `${res.appliedChanges[0]}${delta > 0 ? ` (+${delta} pts → ${res.scoreAfter}/100)` : ` (Score: ${res.scoreAfter}/100)`}`
      );
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Auto-fix failed.', 'error');
    } finally {
      setFixing(false);
    }
  };

  const handleApplyManualFix = async (nextDraft: UpsertCvRequest, summary: string) => {
    if (!draft || !evaluation) return;
    setFixing(true);
    try {
      setUndoStack((prev) => [...prev.slice(-9), { draft, evaluation }]);
      setDraft(nextDraft);
      const nextEval = await api.evaluateDraft(nextDraft);
      const delta = nextEval.overallScore - evaluation.overallScore;
      setEvaluation(nextEval);
      notify(
        `${summary}${delta > 0 ? ` (+${delta} pts → ${nextEval.overallScore}/100)` : ` (Score: ${nextEval.overallScore}/100)`}`
      );
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Could not apply fix.', 'error');
    } finally {
      setFixing(false);
    }
  };

  const handleUndoFix = () => {
    if (undoStack.length === 0) return;
    const prev = undoStack[undoStack.length - 1];
    setUndoStack((stack) => stack.slice(0, -1));
    setDraft(prev.draft);
    setEvaluation(prev.evaluation);
    notify('Reverted last fix.');
  };

  const handleSave = async () => {
    if (!draft) return;
    if (!user) {
      onRequireAuth();
      notify('Sign in (or use Demo Login) to save your CV and get a public share link.');
      return;
    }

    setSaving(true);
    try {
      const result = savedId
        ? await api.updateCv(savedId, draft)
        : await api.createCv(draft);
      setSavedId(result.id);
      setPublicSlug(result.publicSlug);
      setEvaluation(result.privateEvaluation);
      onSaved(result);
      notify(savedId ? 'CV saved & private score updated.' : 'CV saved! Public link is ready.');
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to save CV.', 'error');
    } finally {
      setSaving(false);
    }
  };

  const handleSavePhoto = async (nextPhotoUrl: string | null) => {
    if (!draft) return;
    const updatedDraft: UpsertCvRequest = { ...draft, photoUrl: nextPhotoUrl };
    setDraft(updatedDraft);

    if (!user) {
      setShowPhotoModal(false);
      notify(
        nextPhotoUrl
          ? 'Picture applied to your CV! Sign in and click Save CV to store it in the database.'
          : 'Picture removed from preview.'
      );
      return;
    }

    setSavingPhoto(true);
    try {
      if (savedId) {
        await api.updateCvPhoto(savedId, nextPhotoUrl);
        notify(nextPhotoUrl ? 'Picture saved to database!' : 'Picture removed from database.');
      } else {
        const created = await api.createCv(updatedDraft);
        setSavedId(created.id);
        setPublicSlug(created.publicSlug);
        setEvaluation(created.privateEvaluation);
        onSaved(created);
        notify(nextPhotoUrl ? 'CV and picture saved to database!' : 'CV saved to database.');
      }
      setShowPhotoModal(false);
    } catch (err) {
      notify(err instanceof ApiError ? err.message : 'Failed to save picture to database.', 'error');
    } finally {
      setSavingPhoto(false);
    }
  };

  const copyShareUrl = () => {
    if (!publicSlug) return;
    const url = `${window.location.origin}/cv/${publicSlug}`;
    navigator.clipboard.writeText(url).then(() => {
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
      notify('Public CV link copied (private rating is hidden).');
    });
  };

  return (
    <div className="space-y-6">
      {/* Hero LinkedIn Import Card */}
      <section
        className="no-print rounded-2xl p-6 sm:p-8 text-white shadow-lg"
        style={{
          background: 'linear-gradient(135deg, var(--ic-hero-from), var(--ic-hero-to))',
        }}
      >
        <div className="max-w-3xl space-y-3">
          <div className="inline-flex items-center gap-2 rounded-full bg-white/15 px-3 py-1 text-xs font-semibold backdrop-blur-sm">
            <Sparkles className="h-3.5 w-3.5" />
            LinkedIn → Polished Template CV + Strictly Private Score
          </div>
          <h1 className="text-2xl sm:text-4xl font-bold tracking-tight">
            Build an online CV from your LinkedIn link — and see your private rating.
          </h1>
          <p className="text-sm sm:text-base text-white/85">
            Paste your LinkedIn profile URL to generate a recruiter-ready CV in seconds. You get a private breakdown of
            strong points, weak points, and exact improvements that visitors never see.
          </p>
        </div>

        <form onSubmit={handleImport} className="mt-6 space-y-3">
          <div className="flex flex-col sm:flex-row gap-2.5">
            <div className="relative flex-1">
              <Linkedin className="h-4 w-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={linkedInUrl}
                onChange={(e) => setLinkedInUrl(e.target.value)}
                placeholder="https://www.linkedin.com/in/your-profile"
                className="w-full rounded-xl bg-white text-slate-900 pl-10 pr-4 py-3 text-sm shadow-sm focus:outline-none focus:ring-2 focus:ring-white/70"
                required
              />
            </div>
            <button
              type="submit"
              disabled={importing}
              className="rounded-xl bg-slate-950/90 hover:bg-slate-950 text-white px-6 py-3 text-sm font-semibold shadow-sm transition cursor-pointer disabled:opacity-60 whitespace-nowrap"
            >
              {importing ? 'Importing...' : 'Import from LinkedIn URL'}
            </button>
            <input
              ref={pdfInputRef}
              type="file"
              accept="application/pdf,.pdf"
              onChange={handlePdfUpload}
              className="hidden"
            />
            <button
              type="button"
              disabled={importing}
              onClick={() => pdfInputRef.current?.click()}
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-white/15 hover:bg-white/25 border border-white/30 text-white px-4 py-3 text-sm font-semibold transition cursor-pointer disabled:opacity-60 whitespace-nowrap"
              title="On LinkedIn: open your profile → Resources / More → Save to PDF"
            >
              <FileUp className="h-4 w-4" /> Upload LinkedIn PDF
            </button>
          </div>

          <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-white/85">
            <button
              type="button"
              onClick={() => setShowPasteBox((v) => !v)}
              className="underline hover:text-white cursor-pointer"
            >
              {showPasteBox
                ? 'Hide LinkedIn text paste'
                : '+ Paste LinkedIn page text (Ctrl+A, Ctrl+C)'}
            </button>
            <button
              type="button"
              onClick={() => setShowPdfHelp(true)}
              className="inline-flex items-center gap-1 underline font-semibold hover:text-white cursor-pointer"
            >
              <HelpCircle className="h-3.5 w-3.5" /> How to download LinkedIn PDF? (Visual guide)
            </button>
            <button
              type="button"
              onClick={() => onNavigatePublic('alex-morgan-demo')}
              className="inline-flex items-center gap-1 hover:text-white cursor-pointer"
            >
              View sample public CV <ExternalLink className="h-3 w-3" />
            </button>
          </div>

          {showPasteBox && (
            <textarea
              value={rawProfileText}
              onChange={(e) => setRawProfileText(e.target.value)}
              rows={4}
              placeholder="Optional: Paste text copied from LinkedIn (Name, Headline, About, Experience, Education, Skills)..."
              className="w-full rounded-xl bg-white/95 text-slate-900 p-3 text-xs focus:outline-none"
            />
          )}
        </form>
      </section>

      {importNote && (
        <div
          className={`no-print rounded-xl border px-4 py-3 text-xs flex flex-col sm:flex-row sm:items-center justify-between gap-3 ${
            importSourceMode === 'LinkedInAuthwall'
              ? 'border-amber-300 bg-amber-50 text-amber-950'
              : 'border-[var(--ic-border)] bg-[var(--ic-panel)] text-[var(--ic-text)]'
          }`}
        >
          <div>
            <strong>{importSourceMode === 'LinkedInAuthwall' ? 'LinkedIn Restricted Public View:' : 'Import Summary:'}</strong>{' '}
            {importNote}
          </div>
          <div className="flex items-center gap-2 shrink-0">
            <Button
              type="button"
              size="sm"
              variant="ghost"
              onClick={() => setShowPdfHelp(true)}
            >
              <HelpCircle className="h-3.5 w-3.5" /> Guide
            </Button>
            <Button
              type="button"
              size="sm"
              variant="secondary"
              onClick={() => pdfInputRef.current?.click()}
            >
              <FileUp className="h-3.5 w-3.5" /> Upload LinkedIn PDF
            </Button>
          </div>
        </div>
      )}

      {/* Workspace once a CV draft is active */}
      {draft && evaluation ? (
        <div className="space-y-5">
          {/* Action Toolbar */}
          <Card className="no-print p-3.5 sm:p-4 flex flex-col lg:flex-row lg:items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-1.5">
              <span className="text-xs font-semibold text-[var(--ic-muted)] mr-1">
                Templates ({templates.length}):
              </span>
              {templates.map((t) => (
                <button
                  key={t.key}
                  type="button"
                  title={t.description}
                  onClick={() => setDraft({ ...draft, templateKey: t.key })}
                  className={`inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1.5 text-xs font-semibold transition cursor-pointer ${
                    draft.templateKey === t.key
                      ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)] shadow-sm'
                      : 'bg-[var(--ic-surface-alt)] text-[var(--ic-text)] hover:opacity-80'
                  }`}
                >
                  <span
                    className="h-2.5 w-2.5 rounded-full shrink-0 border border-white/50"
                    style={{ backgroundColor: t.accentColor }}
                  />
                  {t.name}
                </button>
              ))}
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <Button variant="secondary" size="sm" onClick={() => window.print()}>
                <Printer className="h-3.5 w-3.5" /> Print / PDF
              </Button>
              {publicSlug && draft.isPublic && (
                <>
                  <Button variant="secondary" size="sm" onClick={copyShareUrl}>
                    {copied ? <Check className="h-3.5 w-3.5 text-emerald-600" /> : <Copy className="h-3.5 w-3.5" />}
                    {copied ? 'Copied' : 'Copy Public Link'}
                  </Button>
                  <Button variant="secondary" size="sm" onClick={() => onNavigatePublic(publicSlug)}>
                    <ExternalLink className="h-3.5 w-3.5" /> View Public CV
                  </Button>
                </>
              )}
              <Button size="sm" onClick={handleSave} disabled={saving}>
                <Save className="h-3.5 w-3.5" /> {saving ? 'Saving...' : savedId ? 'Save Changes' : 'Save CV'}
              </Button>
            </div>
          </Card>

          {/* Responsive Mode Tabs (especially great on mobile/tablet) */}
          <div className="no-print flex items-center gap-2 border-b border-[var(--ic-border)] pb-2 overflow-x-auto">
            <button
              type="button"
              onClick={() => setActiveTab('preview')}
              className={`inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold cursor-pointer whitespace-nowrap ${
                activeTab === 'preview'
                  ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]'
                  : 'text-[var(--ic-muted)] hover:bg-[var(--ic-surface)]'
              }`}
            >
              <Eye className="h-3.5 w-3.5" /> Live CV + Private Score
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('edit')}
              className={`inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold cursor-pointer whitespace-nowrap ${
                activeTab === 'edit'
                  ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]'
                  : 'text-[var(--ic-muted)] hover:bg-[var(--ic-surface)]'
              }`}
            >
              <Pencil className="h-3.5 w-3.5" /> Edit CV Details
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('rating')}
              className={`inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-semibold cursor-pointer whitespace-nowrap lg:hidden ${
                activeTab === 'rating'
                  ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]'
                  : 'text-[var(--ic-muted)] hover:bg-[var(--ic-surface)]'
              }`}
            >
              <EyeOff className="h-3.5 w-3.5" /> Private Rating ({evaluation.overallScore}/100)
            </button>
          </div>

          {/* Split Desktop Workspace / Tabbed Mobile Workspace */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
            <div className={`lg:col-span-7 ${activeTab === 'rating' ? 'hidden lg:block' : 'block'}`}>
              {activeTab === 'edit' ? (
                <CvEditorForm
                  draft={draft}
                  templates={templates}
                  onChange={setDraft}
                  onEditPhoto={() => setShowPhotoModal(true)}
                />
              ) : (
                <CvTemplateRenderer cv={draft} onEditPhoto={() => setShowPhotoModal(true)} />
              )}
            </div>

            <div className={`lg:col-span-5 ${activeTab === 'rating' ? 'block' : 'hidden lg:block'}`}>
              <PrivateRatingPanel
                draft={draft}
                evaluation={evaluation}
                evaluating={evaluating}
                fixing={fixing}
                canUndo={undoStack.length > 0}
                onReEvaluate={handleEvaluateDraft}
                onAutoFix={handleAutoFix}
                onApplyManualFix={handleApplyManualFix}
                onUndo={handleUndoFix}
              />
            </div>
          </div>
        </div>
      ) : (
        /* Empty state feature highlights */
        <div className="no-print grid grid-cols-1 md:grid-cols-3 gap-4">
          <Card className="p-5 space-y-2">
            <Badge tone="primary">Step 1</Badge>
            <h3 className="font-bold text-sm flex items-center gap-2 pt-1">
              <Linkedin className="h-4 w-4 text-[var(--ic-primary)]" /> Paste LinkedIn Link
            </h3>
            <p className="text-xs text-[var(--ic-muted)] leading-relaxed">
              Enter your LinkedIn profile URL (or paste your LinkedIn PDF text) to immediately populate a structured CV.
            </p>
          </Card>
          <Card className="p-5 space-y-2">
            <Badge tone="success">Step 2</Badge>
            <h3 className="font-bold text-sm flex items-center gap-2 pt-1">
              <FileText className="h-4 w-4 text-emerald-600" /> Switch Templates & Share
            </h3>
            <p className="text-xs text-[var(--ic-muted)] leading-relaxed">
              Toggle between Executive Classic, Modern Split, Minimalist Editorial, and Tech Grid — share online or print clean PDFs.
            </p>
          </Card>
          <Card className="p-5 space-y-2">
            <Badge tone="warning">Step 3</Badge>
            <h3 className="font-bold text-sm flex items-center gap-2 pt-1">
              <EyeOff className="h-4 w-4 text-amber-600" /> Private Rating & Fixes
            </h3>
            <p className="text-xs text-[var(--ic-muted)] leading-relaxed">
              See your private 0–100 score, ATS readiness, strong points, weak points, and concrete rewrite examples — hidden from recruiters.
            </p>
          </Card>
        </div>
      )}
      {showPdfHelp && (
        <LinkedInPdfHelpModal
          onClose={() => setShowPdfHelp(false)}
          onTriggerUpload={() => pdfInputRef.current?.click()}
        />
      )}

      {showPhotoModal && draft && (
        <PhotoUploadModal
          currentPhotoUrl={draft.photoUrl}
          fullName={draft.fullName}
          isSignedIn={Boolean(user)}
          saving={savingPhoto}
          onSave={handleSavePhoto}
          onClose={() => setShowPhotoModal(false)}
        />
      )}
    </div>
  );
}
