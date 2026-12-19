import {
  AlertTriangle,
  CheckCircle2,
  EyeOff,
  HelpCircle,
  Lightbulb,
  RefreshCw,
  Sparkles,
  TrendingUp,
  Undo2,
  Wand2,
  Wrench,
} from 'lucide-react';
import { useState } from 'react';
import type { PrivateEvaluationResponse, UpsertCvRequest } from '../../types/cv';
import { Badge, Button, Card, ScoreRing } from '../ui/UiPrimitives';
import { InlineQuickFix } from './InlineQuickFix';

interface Props {
  draft: UpsertCvRequest;
  evaluation: PrivateEvaluationResponse;
  evaluating?: boolean;
  fixing?: boolean;
  canUndo?: boolean;
  onReEvaluate?: () => void;
  onAutoFix: (fixCode?: string) => Promise<void>;
  onApplyManualFix: (nextDraft: UpsertCvRequest, summary: string) => Promise<void>;
  onUndo?: () => void;
}

function MeterBar({ label, value, tooltip }: { label: string; value: number; tooltip?: string }) {
  const barColor =
    value >= 80 ? 'bg-emerald-500' : value >= 65 ? 'bg-sky-500' : value >= 50 ? 'bg-amber-500' : 'bg-rose-500';
  return (
    <div className="space-y-1">
      <div className="flex items-center justify-between text-xs gap-1">
        <span className="font-medium text-[var(--ic-muted)] inline-flex items-center gap-1" title={tooltip}>
          {label}
          {tooltip && <HelpCircle className="h-3 w-3 opacity-70 shrink-0" />}
        </span>
        <span className="font-bold">{value}%</span>
      </div>
      <div className="h-2 w-full rounded-full bg-[var(--ic-surface-alt)] overflow-hidden">
        <div className={`h-full rounded-full transition-all duration-500 ${barColor}`} style={{ width: `${value}%` }} />
      </div>
    </div>
  );
}

export function PrivateRatingPanel({
  draft,
  evaluation,
  evaluating,
  fixing,
  canUndo,
  onReEvaluate,
  onAutoFix,
  onApplyManualFix,
  onUndo,
}: Props) {
  const [showAtsHelp, setShowAtsHelp] = useState(false);
  const [activeFixKey, setActiveFixKey] = useState<string | null>(null);

  const autoFixableCount = new Set(
    [
      ...evaluation.weakPoints.filter((w) => w.canAutoFix && w.fixCode).map((w) => w.fixCode!),
      ...evaluation.improvements.filter((i) => i.canAutoFix && i.fixCode).map((i) => i.fixCode!),
    ]
  ).size;

  const handleTriggerFix = async (key: string, fixCode?: string | null, canAutoFix?: boolean) => {
    if (!fixCode) return;
    if (canAutoFix) {
      setActiveFixKey(null);
      await onAutoFix(fixCode);
      return;
    }
    setActiveFixKey((prev) => (prev === key ? null : key));
  };

  return (
    <div className="space-y-5 no-print">
      {/* Privacy Guarantee Banner */}
      <div className="rounded-xl border border-amber-300/70 bg-amber-50/90 dark:bg-amber-950/30 p-3.5 flex items-start gap-3 text-amber-950">
        <div className="rounded-lg bg-amber-200/70 p-2 text-amber-900 shrink-0">
          <EyeOff className="h-4 w-4" />
        </div>
        <div className="text-xs leading-relaxed">
          <p className="font-bold text-amber-950">Private Rating — Visible Only to You</p>
          <p className="text-amber-900/90 mt-0.5">
            Your CV score, weak points, strong points, and rewrite tips are strictly private. They are never shown on your
            public CV link or included when exporting to PDF.
          </p>
        </div>
      </div>

      {/* Overall Score & 4 Pillars */}
      <Card className="p-5 space-y-5">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div className="flex items-center gap-4">
            <ScoreRing score={evaluation.overallScore} grade={evaluation.grade} />
            <div>
              <p className="text-xs font-semibold uppercase tracking-wider text-[var(--ic-muted)]">Private CV Score</p>
              <h3 className="text-lg font-bold mt-0.5">
                {evaluation.overallScore >= 85
                  ? 'Recruiter-Ready CV'
                  : evaluation.overallScore >= 70
                    ? 'Strong Base — Polish for Top 10%'
                    : 'Needs Targeted Improvements'}
              </h3>
              <p className="text-xs text-[var(--ic-muted)] mt-1">
                {evaluation.strongPoints.length} strong points · {evaluation.weakPoints.length} weak points ·{' '}
                {evaluation.improvements.length} action items
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {canUndo && onUndo && (
              <Button variant="secondary" size="sm" onClick={onUndo} disabled={fixing}>
                <Undo2 className="h-3.5 w-3.5" /> Undo
              </Button>
            )}
            {onReEvaluate && (
              <Button variant="secondary" size="sm" onClick={onReEvaluate} disabled={evaluating || fixing}>
                <RefreshCw className={`h-3.5 w-3.5 ${evaluating ? 'animate-spin' : ''}`} />
                {evaluating ? 'Scoring...' : 'Re-Score'}
              </Button>
            )}
          </div>
        </div>

        {/* 1-Click Auto-Fix Banner when auto-fixable items exist */}
        {autoFixableCount > 0 && (
          <div className="rounded-xl border border-[var(--ic-primary)]/30 bg-[var(--ic-panel)] p-3 flex flex-col sm:flex-row sm:items-center justify-between gap-2.5">
            <div className="text-xs">
              <p className="font-bold flex items-center gap-1.5">
                <Wand2 className="h-3.5 w-3.5 text-[var(--ic-primary)]" />
                {autoFixableCount} instant auto-fix{autoFixableCount === 1 ? '' : 'es'} available
              </p>
              <p className="text-[11px] text-[var(--ic-muted)]">
                Automatically polish passive verbs, clichés, headline/summary, verbose bullets &amp; ATS skill alignment.
              </p>
            </div>
            <Button size="sm" onClick={() => onAutoFix('all')} disabled={fixing} className="shrink-0">
              <Wand2 className="h-3.5 w-3.5" />
              {fixing ? 'Applying...' : 'Auto-Fix Quick Wins'}
            </Button>
          </div>
        )}

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3.5 pt-2 border-t border-[var(--ic-border)]">
          <MeterBar
            label="ATS Readiness"
            value={evaluation.atsReadinessScore}
            tooltip="Applicant Tracking System (ATS) Readiness: measures how well recruiting software can parse your skills, keywords, dates, and clean bullet formatting."
          />
          <MeterBar
            label="Quantified Impact"
            value={evaluation.impactScore}
            tooltip="Measures whether your experience bullets include concrete numbers (%, £/$, scale, latency) and strong action verbs."
          />
          <MeterBar
            label="Completeness"
            value={evaluation.completenessScore}
            tooltip="Checks contact header details (email, phone, location, LinkedIn/portfolio) plus education, projects, and certifications."
          />
          <MeterBar
            label="Clarity & Readability"
            value={evaluation.clarityScore}
            tooltip="Evaluates headline specificity, executive summary length, cliché-free phrasing, and concise 1–2 line bullets."
          />
        </div>

        <div className="text-xs">
          <button
            type="button"
            onClick={() => setShowAtsHelp((v) => !v)}
            className="inline-flex items-center gap-1 text-[var(--ic-primary)] font-semibold hover:underline cursor-pointer"
          >
            <HelpCircle className="h-3.5 w-3.5" />
            {showAtsHelp ? 'Hide ATS explanation' : 'What is ATS Readiness?'}
          </button>
          {showAtsHelp && (
            <p className="mt-1.5 rounded-lg bg-[var(--ic-surface-alt)] border border-[var(--ic-border)] p-3 text-[11px] leading-relaxed text-[var(--ic-muted)]">
              <strong className="text-[var(--ic-text)]">ATS (Applicant Tracking System)</strong> is the automated
              screening software (like Workday, Greenhouse, Lever, or Taleo) that most companies use to scan CVs before
              a human recruiter reads them. A high <strong>ATS Readiness</strong> score means your CV has clear skills
              keywords backed up by real work experience, consistent employment dates, and scannable bullet points.
            </p>
          )}
        </div>

        {/* Category breakdown */}
        <div className="space-y-2 pt-2 border-t border-[var(--ic-border)]">
          <p className="text-xs font-semibold uppercase tracking-wider text-[var(--ic-muted)]">Category Breakdown</p>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
            {evaluation.categoryScores.map((cat) => (
              <div
                key={cat.category}
                className="flex items-center justify-between rounded-lg bg-[var(--ic-surface-alt)] px-3 py-2 text-xs"
              >
                <span className="font-medium truncate pr-2">{cat.category}</span>
                <span className="font-bold shrink-0">
                  {cat.score}/{cat.maxScore}
                </span>
              </div>
            ))}
          </div>
        </div>
      </Card>

      {/* Weak Points — Every card directly fixable! */}
      <Card className="p-5 space-y-3">
        <div className="flex items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <AlertTriangle className="h-4 w-4 text-rose-600" />
            <h4 className="text-sm font-bold">Weak Points ({evaluation.weakPoints.length})</h4>
          </div>
          {evaluation.weakPoints.length > 0 && (
            <span className="text-[11px] text-[var(--ic-muted)]">Click Fix on any item</span>
          )}
        </div>
        {evaluation.weakPoints.length === 0 ? (
          <p className="text-xs text-emerald-700 font-medium">No major weak points detected — great job!</p>
        ) : (
          <ul className="space-y-2.5">
            {evaluation.weakPoints.map((wp, idx) => {
              const tone = wp.severity === 'High' ? 'danger' : wp.severity === 'Medium' ? 'warning' : 'neutral';
              const cardKey = `weak-${idx}-${wp.fixCode ?? ''}`;
              const isOpen = activeFixKey === cardKey;
              return (
                <li
                  key={cardKey}
                  className="rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3 text-xs space-y-1.5"
                >
                  <div className="flex items-center justify-between gap-2 flex-wrap">
                    <span className="font-bold">{wp.title}</span>
                    <div className="flex items-center gap-1.5">
                      <Badge tone={tone}>{wp.severity}</Badge>
                      {wp.fixCode && (
                        <Button
                          type="button"
                          size="sm"
                          variant={wp.canAutoFix ? 'primary' : 'secondary'}
                          disabled={fixing}
                          onClick={() => handleTriggerFix(cardKey, wp.fixCode, wp.canAutoFix)}
                          className="!py-1 !px-2.5 !text-[11px]"
                        >
                          {wp.canAutoFix ? (
                            <>
                              <Wand2 className="h-3 w-3" /> Auto-Fix
                            </>
                          ) : (
                            <>
                              <Wrench className="h-3 w-3" /> {isOpen ? 'Close' : 'Fix This'}
                            </>
                          )}
                        </Button>
                      )}
                    </div>
                  </div>
                  <p className="text-[var(--ic-muted)] leading-relaxed">{wp.detail}</p>
                  {isOpen && wp.fixCode && (
                    <InlineQuickFix
                      fixCode={wp.fixCode}
                      draft={draft}
                      onApplyDraft={onApplyManualFix}
                      onCancel={() => setActiveFixKey(null)}
                    />
                  )}
                </li>
              );
            })}
          </ul>
        )}
      </Card>

      {/* How to Improve — Every card directly fixable! */}
      <Card className="p-5 space-y-3">
        <div className="flex items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <Lightbulb className="h-4 w-4 text-[var(--ic-primary)]" />
            <h4 className="text-sm font-bold">How to Improve Your CV ({evaluation.improvements.length})</h4>
          </div>
          {evaluation.improvements.length > 0 && (
            <span className="text-[11px] text-[var(--ic-muted)]">Apply fixes live</span>
          )}
        </div>
        {evaluation.improvements.length === 0 ? (
          <p className="text-xs text-[var(--ic-muted)]">Your CV is already hitting every benchmark!</p>
        ) : (
          <div className="space-y-3">
            {evaluation.improvements.map((imp, idx) => {
              const cardKey = `imp-${idx}-${imp.fixCode ?? ''}`;
              const isOpen = activeFixKey === cardKey;
              return (
                <div
                  key={cardKey}
                  className="rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3.5 text-xs space-y-2"
                >
                  <div className="flex items-center justify-between gap-2 flex-wrap">
                    <span className="font-bold flex items-center gap-1.5">
                      <Sparkles className="h-3.5 w-3.5 text-[var(--ic-primary)]" />
                      {imp.actionTitle}
                    </span>
                    <div className="flex items-center gap-1.5">
                      <Badge tone="primary">
                        <TrendingUp className="h-3 w-3" />+{imp.estimatedScoreGain} pts
                      </Badge>
                      {imp.fixCode && (
                        <Button
                          type="button"
                          size="sm"
                          variant={imp.canAutoFix ? 'primary' : 'secondary'}
                          disabled={fixing}
                          onClick={() => handleTriggerFix(cardKey, imp.fixCode, imp.canAutoFix)}
                          className="!py-1 !px-2.5 !text-[11px]"
                        >
                          {imp.canAutoFix ? (
                            <>
                              <Wand2 className="h-3 w-3" /> Auto-Fix
                            </>
                          ) : (
                            <>
                              <Wrench className="h-3 w-3" /> {isOpen ? 'Close' : 'Fix This'}
                            </>
                          )}
                        </Button>
                      )}
                    </div>
                  </div>
                  <p className="text-[var(--ic-muted)] leading-relaxed">{imp.recommendation}</p>
                  {imp.exampleRewrite && (
                    <div className="rounded-md bg-[var(--ic-surface)] border border-[var(--ic-border)] p-2.5 text-[11px] font-mono leading-relaxed">
                      {imp.exampleRewrite}
                    </div>
                  )}
                  {isOpen && imp.fixCode && (
                    <InlineQuickFix
                      fixCode={imp.fixCode}
                      draft={draft}
                      onApplyDraft={onApplyManualFix}
                      onCancel={() => setActiveFixKey(null)}
                    />
                  )}
                </div>
              );
            })}
          </div>
        )}
      </Card>

      {/* Strong Points */}
      <Card className="p-5 space-y-3">
        <div className="flex items-center gap-2">
          <CheckCircle2 className="h-4 w-4 text-emerald-600" />
          <h4 className="text-sm font-bold">Strong Points ({evaluation.strongPoints.length})</h4>
        </div>
        {evaluation.strongPoints.length === 0 ? (
          <p className="text-xs text-[var(--ic-muted)]">
            Apply the fixes above to unlock strong point highlights.
          </p>
        ) : (
          <ul className="space-y-2.5">
            {evaluation.strongPoints.map((sp, idx) => (
              <li
                key={idx}
                className="rounded-lg border border-emerald-200/80 bg-emerald-50/50 p-3 text-xs space-y-1 text-slate-900"
              >
                <div className="flex items-center justify-between gap-2">
                  <span className="font-bold text-emerald-900">{sp.title}</span>
                  <Badge tone="success">{sp.category}</Badge>
                </div>
                <p className="text-emerald-950/80 leading-relaxed">{sp.detail}</p>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </div>
  );
}
