import { ArrowRight, Check, Sparkles, TrendingUp, Wand2, X } from 'lucide-react';
import type { AutoFixCvResponse } from '../../types/cv';
import { Badge, Button, Card } from '../ui/UiPrimitives';

interface Props {
  proposal: AutoFixCvResponse;
  onAccept: () => void;
  onCancel: () => void;
}

export function AutoFixPreviewModal({ proposal, onAccept, onCancel }: Props) {
  const delta = proposal.scoreAfter - proposal.scoreBefore;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/65 p-4 backdrop-blur-xs overflow-y-auto">
      <Card className="w-full max-w-3xl p-5 sm:p-6 space-y-5 relative my-8">
        <button
          type="button"
          onClick={onCancel}
          className="absolute right-4 top-4 rounded-lg p-1 text-[var(--ic-muted)] hover:bg-[var(--ic-surface-alt)] cursor-pointer"
          aria-label="Close preview"
        >
          <X className="h-5 w-5" />
        </button>

        {/* Header */}
        <div className="space-y-2 pr-8">
          <div className="flex flex-wrap items-center gap-2">
            <Badge tone="primary">
              <Wand2 className="h-3 w-3" /> {proposal.engineUsed}
            </Badge>
            <Badge tone={delta > 0 ? 'success' : 'neutral'}>
              <TrendingUp className="h-3 w-3" /> Score: {proposal.scoreBefore} → {proposal.scoreAfter}
              {delta > 0 ? ` (+${delta} pts)` : ''} (Grade {proposal.updatedEvaluation.grade})
            </Badge>
          </div>
          <h2 className="text-xl font-bold">Review Before → After Improvements</h2>
          <p className="text-xs text-[var(--ic-muted)]">
            Verify the proposed improvements below. Nothing is changed until you click <strong>Accept &amp; Apply</strong>,
            and you can still click <strong>Undo</strong> anytime afterwards.
          </p>
        </div>

        {/* Summary of Changes */}
        {proposal.appliedChanges.length > 0 && (
          <div className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-panel)] p-3.5 space-y-1.5">
            <p className="text-xs font-bold flex items-center gap-1.5">
              <Sparkles className="h-3.5 w-3.5 text-[var(--ic-primary)]" /> What will be improved:
            </p>
            <ul className="list-disc pl-5 space-y-1 text-xs text-[var(--ic-text)]">
              {proposal.appliedChanges.map((change, idx) => (
                <li key={idx}>{change}</li>
              ))}
            </ul>
          </div>
        )}

        {/* Side-by-Side Diffs */}
        <div className="space-y-3 max-h-[45vh] overflow-y-auto pr-1">
          {proposal.diffs.length === 0 ? (
            <p className="text-xs text-[var(--ic-muted)]">No text changes proposed.</p>
          ) : (
            proposal.diffs.map((diff, idx) => (
              <div
                key={idx}
                className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3.5 space-y-2"
              >
                <p className="text-xs font-bold">{diff.section}</p>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-3 text-xs">
                  <div className="rounded-lg border border-rose-200 bg-rose-50/70 p-2.5 text-rose-950 space-y-1">
                    <span className="text-[10px] font-bold uppercase tracking-wider text-rose-700">Before</span>
                    <p className="whitespace-pre-line leading-relaxed">{diff.before || '(empty)'}</p>
                  </div>
                  <div className="rounded-lg border border-emerald-200 bg-emerald-50/70 p-2.5 text-emerald-950 space-y-1">
                    <span className="text-[10px] font-bold uppercase tracking-wider text-emerald-700 inline-flex items-center gap-1">
                      <ArrowRight className="h-3 w-3" /> After
                    </span>
                    <p className="whitespace-pre-line leading-relaxed">{diff.after}</p>
                  </div>
                </div>
              </div>
            ))
          )}
        </div>

        {/* Footer */}
        <div className="flex flex-wrap items-center justify-end gap-2 pt-2 border-t border-[var(--ic-border)]">
          <Button type="button" variant="secondary" onClick={onCancel}>
            Cancel
          </Button>
          <Button type="button" onClick={onAccept}>
            <Check className="h-4 w-4" /> Accept &amp; Apply Changes
          </Button>
        </div>
      </Card>
    </div>
  );
}
