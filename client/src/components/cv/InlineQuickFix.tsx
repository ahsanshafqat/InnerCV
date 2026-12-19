import { Check, Plus, X } from 'lucide-react';
import { useMemo, useState } from 'react';
import type { UpsertCvRequest } from '../../types/cv';
import { Button } from '../ui/UiPrimitives';

interface Props {
  fixCode: string;
  draft: UpsertCvRequest;
  onApplyDraft: (nextDraft: UpsertCvRequest, summary: string) => Promise<void>;
  onCancel: () => void;
}

const inputCls =
  'w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-2.5 py-1.5 text-xs text-[var(--ic-text)] focus:outline-none focus:ring-2 focus:ring-[var(--ic-primary)]';

const METRIC_REGEX = /(\d+([.,]\d+)?\s*(%|x|\+|k|m|b|ms|s|hrs?|hours?|days?|users?|customers?|engineers?|clients?|projects?)|[$£€]\s*\d+)/i;

function suggestSkillsForProfile(draft: UpsertCvRequest): string[] {
  const text = `${draft.headline} ${draft.summary} ${draft.profileData.experiences.map((e) => `${e.role} ${e.highlights.join(' ')}`).join(' ')}`.toLowerCase();
  const pool: string[] = [];

  if (text.includes('react') || text.includes('frontend') || text.includes('typescript') || text.includes('web')) {
    pool.push('React', 'TypeScript', 'JavaScript', 'Tailwind CSS', 'HTML5', 'CSS3', 'REST APIs', 'Vite', 'Git');
  }
  if (text.includes('.net') || text.includes('c#') || text.includes('backend') || text.includes('api') || text.includes('engineer') || text.includes('developer')) {
    pool.push('C#', '.NET', 'ASP.NET Core', 'Entity Framework Core', 'SQL', 'PostgreSQL', 'Docker', 'Azure', 'CI/CD', 'System Design', 'Microservices', 'Git');
  }
  if (text.includes('data') || text.includes('analyst') || text.includes('python')) {
    pool.push('Python', 'SQL', 'Power BI', 'Excel', 'Data Modeling', 'ETL', 'Tableau');
  }
  if (text.includes('manager') || text.includes('lead') || text.includes('product') || text.includes('agile')) {
    pool.push('Agile / Scrum', 'Stakeholder Management', 'Roadmap Strategy', 'Team Leadership', 'Cross-Functional Delivery', 'KPIs');
  }
  if (pool.length === 0) {
    pool.push('Project Management', 'Stakeholder Communication', 'Problem Solving', 'Data Analysis', 'Leadership', 'Agile', 'Process Optimization', 'Strategic Planning');
  }

  const existing = new Set(draft.profileData.skills.map((s) => s.toLowerCase()));
  return Array.from(new Set(pool)).filter((s) => !existing.has(s.toLowerCase())).slice(0, 12);
}

export function InlineQuickFix({ fixCode, draft, onApplyDraft, onCancel }: Props) {
  const [busy, setBusy] = useState(false);

  // Single-field contact inputs
  const [singleVal, setSingleVal] = useState(() => {
    if (fixCode === 'missing_email') return draft.email || '';
    if (fixCode === 'missing_phone') return draft.phone || '';
    if (fixCode === 'missing_location') return draft.location || '';
    if (fixCode === 'missing_linkedin') return draft.linkedInUrl || 'https://www.linkedin.com/in/';
    if (fixCode === 'missing_website') return draft.websiteUrl || 'https://github.com/';
    return '';
  });

  // Add skills state
  const suggestedChips = useMemo(() => suggestSkillsForProfile(draft), [draft]);
  const [selectedChips, setSelectedChips] = useState<string[]>([]);
  const [customSkillInput, setCustomSkillInput] = useState('');

  // Quantified metrics / bullet editor state (first 4 unquantified bullets)
  const unquantifiedBullets = useMemo(() => {
    const list: { expIdx: number; bulletIdx: number; role: string; text: string }[] = [];
    draft.profileData.experiences.forEach((exp, expIdx) => {
      exp.highlights.forEach((h, bulletIdx) => {
        if (h.trim() && !METRIC_REGEX.test(h)) {
          list.push({ expIdx, bulletIdx, role: `${exp.role} @ ${exp.company}`, text: h });
        }
      });
    });
    return list.slice(0, 4);
  }, [draft]);

  const [bulletEdits, setBulletEdits] = useState<Record<string, string>>(() => {
    const map: Record<string, string> = {};
    unquantifiedBullets.forEach((b) => {
      map[`${b.expIdx}:${b.bulletIdx}`] = b.text;
    });
    return map;
  });

  // Sparse bullets state
  const [targetExpIdx, setTargetExpIdx] = useState(0);
  const [newBullet1, setNewBullet1] = useState('');
  const [newBullet2, setNewBullet2] = useState('');

  // Missing dates state
  const [dateEdits, setDateEdits] = useState<Record<number, { start: string; end: string }>>(() => {
    const map: Record<number, { start: string; end: string }> = {};
    draft.profileData.experiences.forEach((e, idx) => {
      if (!e.startDate.trim()) {
        map[idx] = { start: '', end: e.endDate || 'Present' };
      }
    });
    return map;
  });

  // Quick Add Role
  const [newRole, setNewRole] = useState({ role: '', company: '', startDate: '', endDate: 'Present', bullet: '' });

  // Quick Add Education
  const [newEdu, setNewEdu] = useState({ institution: '', degree: '', fieldOfStudy: '', startYear: '', endYear: '' });

  // Quick Add Project or Certification
  const [credMode, setCredMode] = useState<'cert' | 'project'>('cert');
  const [newCert, setNewCert] = useState({ name: '', issuer: '', year: '' });
  const [newProj, setNewProj] = useState({ name: '', description: '' });

  const runApply = async (next: UpsertCvRequest, summary: string) => {
    setBusy(true);
    try {
      await onApplyDraft(next, summary);
      onCancel();
    } finally {
      setBusy(false);
    }
  };

  // 1. Contact fields
  if (['missing_email', 'missing_phone', 'missing_location', 'missing_linkedin', 'missing_website'].includes(fixCode)) {
    const meta: Record<string, { label: string; placeholder: string; key: keyof UpsertCvRequest }> = {
      missing_email: { label: 'Professional Email', placeholder: 'firstname.lastname@example.com', key: 'email' },
      missing_phone: { label: 'Phone Number', placeholder: '+44 7700 900123', key: 'phone' },
      missing_location: { label: 'City & Country', placeholder: 'London, United Kingdom', key: 'location' },
      missing_linkedin: { label: 'LinkedIn Profile URL', placeholder: 'https://www.linkedin.com/in/your-name', key: 'linkedInUrl' },
      missing_website: { label: 'Portfolio / GitHub URL', placeholder: 'https://github.com/yourhandle', key: 'websiteUrl' },
    };
    const cfg = meta[fixCode];

    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2">
        <label className="block text-[11px] font-bold">{cfg.label}</label>
        <div className="flex gap-2">
          <input
            className={inputCls}
            value={singleVal}
            onChange={(e) => setSingleVal(e.target.value)}
            placeholder={cfg.placeholder}
            autoFocus
          />
          <Button
            size="sm"
            disabled={busy || !singleVal.trim()}
            onClick={() => runApply({ ...draft, [cfg.key]: singleVal.trim() }, `Added ${cfg.label}.`)}
          >
            <Check className="h-3.5 w-3.5" /> Apply
          </Button>
          <Button size="sm" variant="ghost" onClick={onCancel}>
            <X className="h-3.5 w-3.5" />
          </Button>
        </div>
      </div>
    );
  }

  // 2. Add Skills
  if (fixCode === 'add_skills') {
    const toggleChip = (skill: string) => {
      setSelectedChips((prev) => (prev.includes(skill) ? prev.filter((s) => s !== skill) : [...prev, skill]));
    };

    const handleApplySkills = () => {
      const typed = customSkillInput
        .split(',')
        .map((s) => s.trim())
        .filter(Boolean);
      const merged = Array.from(new Set([...draft.profileData.skills, ...selectedChips, ...typed]));
      void runApply(
        { ...draft, profileData: { ...draft.profileData, skills: merged } },
        `Added ${merged.length - draft.profileData.skills.length} skill(s) to your CV.`
      );
    };

    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2.5">
        <p className="text-[11px] font-bold">Tap skills that match your experience (or type your own):</p>
        <div className="flex flex-wrap gap-1.5">
          {suggestedChips.map((chip) => {
            const active = selectedChips.includes(chip);
            return (
              <button
                key={chip}
                type="button"
                onClick={() => toggleChip(chip)}
                className={`rounded-full px-2.5 py-1 text-[11px] font-semibold transition cursor-pointer ${
                  active
                    ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]'
                    : 'bg-[var(--ic-surface-alt)] border border-[var(--ic-border)] text-[var(--ic-text)] hover:opacity-80'
                }`}
              >
                {active ? '✓ ' : '+ '}
                {chip}
              </button>
            );
          })}
        </div>
        <input
          className={inputCls}
          value={customSkillInput}
          onChange={(e) => setCustomSkillInput(e.target.value)}
          placeholder="Or type comma-separated skills (e.g., AWS, Kubernetes, GraphQL)"
        />
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button
            size="sm"
            disabled={busy || (selectedChips.length === 0 && !customSkillInput.trim())}
            onClick={handleApplySkills}
          >
            <Check className="h-3.5 w-3.5" /> Add Selected Skills
          </Button>
        </div>
      </div>
    );
  }

  // 3. Add Quantified Metrics to existing bullets
  if (fixCode === 'add_metrics') {
    const appendSnippet = (key: string, snippet: string) => {
      setBulletEdits((prev) => {
        const cur = (prev[key] ?? '').trim().replace(/\.$/, '');
        return { ...prev, [key]: `${cur}${snippet}.` };
      });
    };

    const handleApplyMetrics = () => {
      const nextExps = draft.profileData.experiences.map((exp, expIdx) => ({
        ...exp,
        highlights: exp.highlights.map((h, bIdx) => {
          const k = `${expIdx}:${bIdx}`;
          return bulletEdits[k] !== undefined ? bulletEdits[k].trim() : h;
        }),
      }));
      void runApply(
        { ...draft, profileData: { ...draft.profileData, experiences: nextExps } },
        'Updated experience bullets with quantified metrics.'
      );
    };

    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-3">
        <p className="text-[11px] font-bold">
          Add real numbers (%, users, £/$, hours saved, team size) to your bullets below:
        </p>
        {unquantifiedBullets.length === 0 ? (
          <p className="text-[11px] text-[var(--ic-muted)]">Add experience bullets first, then include measurable numbers.</p>
        ) : (
          <div className="space-y-3">
            {unquantifiedBullets.map((b) => {
              const key = `${b.expIdx}:${b.bulletIdx}`;
              return (
                <div key={key} className="space-y-1.5">
                  <p className="text-[10px] font-semibold text-[var(--ic-muted)]">{b.role}</p>
                  <textarea
                    rows={2}
                    className={inputCls}
                    value={bulletEdits[key] ?? b.text}
                    onChange={(e) => setBulletEdits((prev) => ({ ...prev, [key]: e.target.value }))}
                  />
                  <div className="flex flex-wrap gap-1">
                    {[
                      { label: '+ % faster', text: ', improving speed by 30%' },
                      { label: '+ users served', text: ' for 10k+ active users' },
                      { label: '+ hrs saved', text: ', saving 5 hours/week' },
                      { label: '+ team size', text: ' across a team of 5 engineers' },
                    ].map((q) => (
                      <button
                        key={q.label}
                        type="button"
                        onClick={() => appendSnippet(key, q.text)}
                        className="rounded bg-[var(--ic-surface-alt)] border border-[var(--ic-border)] px-2 py-0.5 text-[10px] font-medium hover:opacity-80 cursor-pointer"
                      >
                        {q.label}
                      </button>
                    ))}
                  </div>
                </div>
              );
            })}
          </div>
        )}
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button size="sm" disabled={busy || unquantifiedBullets.length === 0} onClick={handleApplyMetrics}>
            <Check className="h-3.5 w-3.5" /> Save Quantified Bullets
          </Button>
        </div>
      </div>
    );
  }

  // 4. Sparse bullets — add 1-2 achievement bullets to a role
  if (fixCode === 'sparse_bullets') {
    const handleAddBullets = () => {
      const additions = [newBullet1.trim(), newBullet2.trim()].filter(Boolean);
      if (additions.length === 0) return;
      const nextExps = draft.profileData.experiences.map((exp, idx) =>
        idx === targetExpIdx
          ? { ...exp, highlights: [...exp.highlights.filter((h) => h.trim().length >= 25), ...additions] }
          : exp
      );
      void runApply(
        { ...draft, profileData: { ...draft.profileData, experiences: nextExps } },
        `Added ${additions.length} impact bullet(s) to ${draft.profileData.experiences[targetExpIdx]?.role || 'role'}.`
      );
    };

    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2.5">
        <label className="block text-[11px] font-bold">Select role &amp; add outcome bullets (Action Verb + Metric):</label>
        <select
          className={inputCls}
          value={targetExpIdx}
          onChange={(e) => setTargetExpIdx(Number(e.target.value))}
        >
          {draft.profileData.experiences.map((e, i) => (
            <option key={i} value={i}>
              {e.role || 'Role'} — {e.company || 'Company'} ({e.highlights.length} bullets)
            </option>
          ))}
        </select>
        <input
          className={inputCls}
          value={newBullet1}
          onChange={(e) => setNewBullet1(e.target.value)}
          placeholder="e.g., Engineered API improvements that cut response times by 35% for 20k users."
        />
        <input
          className={inputCls}
          value={newBullet2}
          onChange={(e) => setNewBullet2(e.target.value)}
          placeholder="Optional 2nd bullet (e.g., Led 4-person delivery squad to ship 3 major releases on schedule.)"
        />
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button size="sm" disabled={busy || (!newBullet1.trim() && !newBullet2.trim())} onClick={handleAddBullets}>
            <Plus className="h-3.5 w-3.5" /> Add Bullets
          </Button>
        </div>
      </div>
    );
  }

  // 5. Missing dates
  if (fixCode === 'missing_dates') {
    const missingRoles = draft.profileData.experiences
      .map((e, idx) => ({ e, idx }))
      .filter(({ e }) => !e.startDate.trim());

    const handleSaveDates = () => {
      const nextExps = draft.profileData.experiences.map((exp, idx) => {
        const edit = dateEdits[idx];
        if (!edit) return exp;
        return {
          ...exp,
          startDate: edit.start.trim() || exp.startDate,
          endDate: edit.end.trim() || exp.endDate,
          isCurrent: (edit.end || '').toLowerCase().includes('present'),
        };
      });
      void runApply(
        { ...draft, profileData: { ...draft.profileData, experiences: nextExps } },
        'Updated missing employment dates.'
      );
    };

    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2.5">
        <p className="text-[11px] font-bold">Add start &amp; end dates for these roles:</p>
        {missingRoles.map(({ e, idx }) => (
          <div key={idx} className="space-y-1">
            <p className="text-[10px] font-semibold text-[var(--ic-muted)]">{e.role} @ {e.company}</p>
            <div className="grid grid-cols-2 gap-2">
              <input
                className={inputCls}
                placeholder="Start (e.g., Jan 2022)"
                value={dateEdits[idx]?.start ?? ''}
                onChange={(ev) =>
                  setDateEdits((prev) => ({ ...prev, [idx]: { start: ev.target.value, end: prev[idx]?.end ?? 'Present' } }))
                }
              />
              <input
                className={inputCls}
                placeholder="End (or Present)"
                value={dateEdits[idx]?.end ?? 'Present'}
                onChange={(ev) =>
                  setDateEdits((prev) => ({ ...prev, [idx]: { start: prev[idx]?.start ?? '', end: ev.target.value } }))
                }
              />
            </div>
          </div>
        ))}
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button size="sm" disabled={busy} onClick={handleSaveDates}>
            <Check className="h-3.5 w-3.5" /> Save Dates
          </Button>
        </div>
      </div>
    );
  }

  // 6. No experience — quick add role
  if (fixCode === 'no_experience') {
    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2">
        <p className="text-[11px] font-bold">Add your most recent role:</p>
        <div className="grid grid-cols-2 gap-2">
          <input className={inputCls} placeholder="Role Title" value={newRole.role} onChange={(e) => setNewRole({ ...newRole, role: e.target.value })} />
          <input className={inputCls} placeholder="Company" value={newRole.company} onChange={(e) => setNewRole({ ...newRole, company: e.target.value })} />
          <input className={inputCls} placeholder="Start (e.g., Jan 2022)" value={newRole.startDate} onChange={(e) => setNewRole({ ...newRole, startDate: e.target.value })} />
          <input className={inputCls} placeholder="End (or Present)" value={newRole.endDate} onChange={(e) => setNewRole({ ...newRole, endDate: e.target.value })} />
        </div>
        <input className={inputCls} placeholder="Key achievement bullet (include a number if possible)" value={newRole.bullet} onChange={(e) => setNewRole({ ...newRole, bullet: e.target.value })} />
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button
            size="sm"
            disabled={busy || !newRole.role.trim() || !newRole.company.trim()}
            onClick={() =>
              runApply(
                {
                  ...draft,
                  profileData: {
                    ...draft.profileData,
                    experiences: [
                      ...draft.profileData.experiences,
                      {
                        role: newRole.role.trim(),
                        company: newRole.company.trim(),
                        location: draft.location,
                        startDate: newRole.startDate.trim(),
                        endDate: newRole.endDate.trim() || 'Present',
                        isCurrent: (newRole.endDate || 'Present').toLowerCase().includes('present'),
                        highlights: newRole.bullet.trim() ? [newRole.bullet.trim()] : [],
                      },
                    ],
                  },
                },
                `Added ${newRole.role} at ${newRole.company}.`
              )
            }
          >
            <Plus className="h-3.5 w-3.5" /> Add Role
          </Button>
        </div>
      </div>
    );
  }

  // 7. Add Education
  if (fixCode === 'add_education') {
    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2">
        <p className="text-[11px] font-bold">Add Education / University:</p>
        <input className={inputCls} placeholder="University or Institution" value={newEdu.institution} onChange={(e) => setNewEdu({ ...newEdu, institution: e.target.value })} />
        <div className="grid grid-cols-2 gap-2">
          <input className={inputCls} placeholder="Degree (e.g., BSc)" value={newEdu.degree} onChange={(e) => setNewEdu({ ...newEdu, degree: e.target.value })} />
          <input className={inputCls} placeholder="Field of Study" value={newEdu.fieldOfStudy} onChange={(e) => setNewEdu({ ...newEdu, fieldOfStudy: e.target.value })} />
          <input className={inputCls} placeholder="Start Year" value={newEdu.startYear} onChange={(e) => setNewEdu({ ...newEdu, startYear: e.target.value })} />
          <input className={inputCls} placeholder="End Year" value={newEdu.endYear} onChange={(e) => setNewEdu({ ...newEdu, endYear: e.target.value })} />
        </div>
        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button
            size="sm"
            disabled={busy || !newEdu.institution.trim()}
            onClick={() =>
              runApply(
                { ...draft, profileData: { ...draft.profileData, educations: [...draft.profileData.educations, newEdu] } },
                `Added education: ${newEdu.institution}.`
              )
            }
          >
            <Plus className="h-3.5 w-3.5" /> Add Education
          </Button>
        </div>
      </div>
    );
  }

  // 8. Add Credentials (Certification or Project)
  if (fixCode === 'add_credentials') {
    return (
      <div className="mt-2.5 rounded-lg border border-[var(--ic-primary)]/40 bg-[var(--ic-surface)] p-3 space-y-2">
        <div className="flex gap-2">
          <button
            type="button"
            onClick={() => setCredMode('cert')}
            className={`rounded px-2.5 py-1 text-[11px] font-semibold cursor-pointer ${
              credMode === 'cert' ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]' : 'bg-[var(--ic-surface-alt)]'
            }`}
          >
            Add Certification
          </button>
          <button
            type="button"
            onClick={() => setCredMode('project')}
            className={`rounded px-2.5 py-1 text-[11px] font-semibold cursor-pointer ${
              credMode === 'project' ? 'bg-[var(--ic-primary)] text-[var(--ic-primary-text)]' : 'bg-[var(--ic-surface-alt)]'
            }`}
          >
            Add Flagship Project
          </button>
        </div>

        {credMode === 'cert' ? (
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
            <input className={inputCls} placeholder="Certification Name" value={newCert.name} onChange={(e) => setNewCert({ ...newCert, name: e.target.value })} />
            <input className={inputCls} placeholder="Issuer (e.g., AWS)" value={newCert.issuer} onChange={(e) => setNewCert({ ...newCert, issuer: e.target.value })} />
            <input className={inputCls} placeholder="Year" value={newCert.year} onChange={(e) => setNewCert({ ...newCert, year: e.target.value })} />
          </div>
        ) : (
          <div className="space-y-2">
            <input className={inputCls} placeholder="Project Name" value={newProj.name} onChange={(e) => setNewProj({ ...newProj, name: e.target.value })} />
            <input className={inputCls} placeholder="Short impact description" value={newProj.description} onChange={(e) => setNewProj({ ...newProj, description: e.target.value })} />
          </div>
        )}

        <div className="flex justify-end gap-2">
          <Button size="sm" variant="ghost" onClick={onCancel}>Cancel</Button>
          <Button
            size="sm"
            disabled={busy || (credMode === 'cert' ? !newCert.name.trim() : !newProj.name.trim())}
            onClick={() =>
              credMode === 'cert'
                ? runApply(
                    { ...draft, profileData: { ...draft.profileData, certifications: [...draft.profileData.certifications, newCert] } },
                    `Added certification: ${newCert.name}.`
                  )
                : runApply(
                    {
                      ...draft,
                      profileData: {
                        ...draft.profileData,
                        projects: [...draft.profileData.projects, { name: newProj.name.trim(), description: newProj.description.trim(), url: '', technologies: [] }],
                      },
                    },
                    `Added project: ${newProj.name}.`
                  )
            }
          >
            <Plus className="h-3.5 w-3.5" /> Add
          </Button>
        </div>
      </div>
    );
  }

  return null;
}
