import { ArrowRight, CheckCircle2, Download, FileUp, MousePointerClick, X } from 'lucide-react';
import { Button, Card } from '../ui/UiPrimitives';

interface Props {
  onClose: () => void;
  onTriggerUpload: () => void;
}

export function LinkedInPdfHelpModal({ onClose, onTriggerUpload }: Props) {
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/65 p-4 backdrop-blur-xs overflow-y-auto">
      <Card className="w-full max-w-3xl p-5 sm:p-6 space-y-5 relative my-8">
        <button
          type="button"
          onClick={onClose}
          className="absolute right-4 top-4 rounded-lg p-1 text-[var(--ic-muted)] hover:bg-[var(--ic-surface-alt)] cursor-pointer"
          aria-label="Close guide"
        >
          <X className="h-5 w-5" />
        </button>

        <div className="pr-8">
          <p className="text-xs font-bold uppercase tracking-wider text-[var(--ic-primary)]">
            Visual Step-by-Step Guide (Takes 10 Seconds)
          </p>
          <h2 className="text-xl font-bold mt-0.5">How to Download Your LinkedIn Profile as PDF</h2>
          <p className="text-xs text-[var(--ic-muted)] mt-1">
            Exporting your official LinkedIn PDF includes 100% of your Work Experience, University/Education, Top Skills,
            Certifications, and Contact info — without LinkedIn blocking anything.
          </p>
        </div>

        {/* 3 Annotated Visual Screenshot Cards */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
          {/* STEP 1 SCREENSHOT */}
          <div className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3.5 flex flex-col justify-between gap-3">
            <div className="space-y-2.5">
              <span className="inline-flex items-center rounded-full bg-[var(--ic-primary)] text-[var(--ic-primary-text)] px-2.5 py-0.5 text-[11px] font-bold">
                Step 1
              </span>
              <h3 className="text-sm font-bold">Open your LinkedIn profile &amp; click &ldquo;Resources&rdquo;</h3>
              <p className="text-xs text-[var(--ic-muted)]">
                Log in to <strong>linkedin.com</strong>, click your photo/name to open your profile, then click{' '}
                <strong>Resources</strong> (shown as <strong>More</strong> on some accounts) below your headline.
              </p>
            </div>

            {/* Annotated Mini LinkedIn Screenshot 1 */}
            <div className="rounded-lg border border-slate-300 bg-white text-slate-900 overflow-hidden shadow-xs text-[10px]">
              <div className="bg-slate-100 border-b border-slate-200 px-2 py-1 flex items-center gap-1">
                <span className="h-2 w-2 rounded-full bg-rose-400" />
                <span className="h-2 w-2 rounded-full bg-amber-400" />
                <span className="h-2 w-2 rounded-full bg-emerald-400" />
                <span className="ml-1 text-[9px] text-slate-500 truncate">linkedin.com/in/your-name</span>
              </div>
              <div className="h-8 bg-gradient-to-r from-sky-700 to-sky-500 relative">
                <div className="h-9 w-9 rounded-full bg-slate-800 border-2 border-white absolute -bottom-4 left-3 flex items-center justify-center text-white font-bold text-[10px]">
                  YOU
                </div>
              </div>
              <div className="pt-5 px-3 pb-3 space-y-2">
                <div>
                  <p className="font-bold text-xs text-slate-900 leading-tight">Your Name</p>
                  <p className="text-[9px] text-slate-500">Senior Engineer · London, UK</p>
                </div>
                <div className="flex flex-wrap items-center gap-1 pt-0.5">
                  <span className="rounded-full bg-sky-600 text-white px-2 py-0.5 text-[9px] font-semibold">
                    Open to
                  </span>
                  <span className="rounded-full border border-sky-600 text-sky-700 px-2 py-0.5 text-[9px] font-semibold">
                    Add section
                  </span>
                  <span className="relative rounded-full border-2 border-rose-500 bg-rose-50 text-rose-700 px-2 py-0.5 text-[9px] font-bold ring-2 ring-rose-300/60">
                    Resources / More
                    <MousePointerClick className="h-3.5 w-3.5 text-rose-600 absolute -right-2 -bottom-2.5 drop-shadow-xs" />
                  </span>
                </div>
              </div>
            </div>
          </div>

          {/* STEP 2 SCREENSHOT */}
          <div className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3.5 flex flex-col justify-between gap-3">
            <div className="space-y-2.5">
              <span className="inline-flex items-center rounded-full bg-[var(--ic-primary)] text-[var(--ic-primary-text)] px-2.5 py-0.5 text-[11px] font-bold">
                Step 2
              </span>
              <h3 className="text-sm font-bold">Click &ldquo;Save to PDF&rdquo; in the dropdown</h3>
              <p className="text-xs text-[var(--ic-muted)]">
                In the menu that opens, click <strong>Save to PDF</strong>. Your browser will immediately download{' '}
                <code className="font-mono font-semibold">Profile.pdf</code> to your Downloads folder.
              </p>
            </div>

            {/* Annotated Mini LinkedIn Screenshot 2 */}
            <div className="rounded-lg border border-slate-300 bg-white text-slate-900 overflow-hidden shadow-xs text-[10px]">
              <div className="bg-slate-100 border-b border-slate-200 px-2 py-1 text-[9px] text-slate-500 font-medium">
                Resources / More Menu
              </div>
              <div className="p-2.5 space-y-1.5">
                <div className="rounded px-2 py-1.5 text-slate-500 flex items-center gap-1.5">
                  <ArrowRight className="h-3 w-3" /> Send profile in a message
                </div>
                <div className="relative rounded-md border-2 border-rose-500 bg-rose-50 px-2 py-1.5 text-rose-800 font-bold flex items-center justify-between ring-2 ring-rose-300/60">
                  <span className="inline-flex items-center gap-1.5">
                    <Download className="h-3.5 w-3.5 text-rose-600" /> Save to PDF
                  </span>
                  <span className="rounded bg-rose-600 text-white px-1.5 py-0.5 text-[8px] uppercase">Click</span>
                </div>
                <div className="rounded px-2 py-1.5 text-slate-500 flex items-center gap-1.5">
                  <CheckCircle2 className="h-3 w-3" /> Build a resume
                </div>
                <div className="rounded px-2 py-1.5 text-slate-400 text-[9px]">About this profile</div>
              </div>
            </div>
          </div>

          {/* STEP 3 SCREENSHOT */}
          <div className="rounded-xl border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-3.5 flex flex-col justify-between gap-3">
            <div className="space-y-2.5">
              <span className="inline-flex items-center rounded-full bg-[var(--ic-primary)] text-[var(--ic-primary-text)] px-2.5 py-0.5 text-[11px] font-bold">
                Step 3
              </span>
              <h3 className="text-sm font-bold">Upload <code className="font-mono">Profile.pdf</code> here</h3>
              <p className="text-xs text-[var(--ic-muted)]">
                Click <strong>Upload LinkedIn PDF</strong> in InnerCV and choose your downloaded{' '}
                <code className="font-mono">Profile.pdf</code>. Every role, university, skill, and your private CV score
                will appear instantly.
              </p>
            </div>

            {/* Annotated Mini InnerCV Screenshot 3 */}
            <div className="rounded-lg border border-slate-300 bg-white text-slate-900 overflow-hidden shadow-xs text-[10px]">
              <div className="bg-slate-100 border-b border-slate-200 px-2 py-1 flex items-center justify-between text-[9px] text-slate-500">
                <span>Downloads</span>
                <span className="text-emerald-700 font-semibold">Saved!</span>
              </div>
              <div className="p-3 space-y-2.5">
                <div className="rounded-md border border-slate-200 bg-slate-50 p-2 flex items-center gap-2">
                  <span className="rounded bg-rose-600 text-white px-1.5 py-1 font-bold text-[9px]">PDF</span>
                  <div className="min-w-0">
                    <p className="font-bold text-slate-900 truncate">Profile.pdf</p>
                    <p className="text-[9px] text-slate-500">Experience · Education · Skills</p>
                  </div>
                </div>
                <div className="rounded-md bg-sky-600 text-white text-center py-1.5 font-semibold flex items-center justify-center gap-1.5">
                  <FileUp className="h-3.5 w-3.5" /> Upload LinkedIn PDF
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Helpful Mobile Note + Action Footer */}
        <div className="rounded-lg border border-[var(--ic-border)] bg-[var(--ic-panel)] px-3.5 py-2.5 text-xs text-[var(--ic-text)]">
          <strong>Using LinkedIn on a phone?</strong> The LinkedIn mobile app hides &ldquo;Save to PDF&rdquo; on some
          devices. Open <strong>linkedin.com</strong> in Chrome/Safari on desktop (or switch to &ldquo;Desktop Site&rdquo;
          in your mobile browser) to see <strong>Resources → Save to PDF</strong>.
        </div>

        <div className="flex flex-wrap items-center justify-end gap-2 pt-1">
          <Button type="button" variant="secondary" onClick={onClose}>
            Close
          </Button>
          <Button
            type="button"
            onClick={() => {
              onClose();
              onTriggerUpload();
            }}
          >
            <FileUp className="h-4 w-4" /> I Have Profile.pdf — Upload Now
          </Button>
        </div>
      </Card>
    </div>
  );
}
