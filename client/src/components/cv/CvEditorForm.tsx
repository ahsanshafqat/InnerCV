import { Camera, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import type { CvTemplate, UpsertCvRequest } from '../../types/cv';
import { Button, Card } from '../ui/UiPrimitives';

interface Props {
  draft: UpsertCvRequest;
  templates: CvTemplate[];
  onChange: (next: UpsertCvRequest) => void;
  onEditPhoto: () => void;
}

const inputCls =
  'w-full rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface)] px-3 py-2 text-sm text-[var(--ic-text)] focus:outline-none focus:ring-2 focus:ring-[var(--ic-primary)]';

export function CvEditorForm({ draft, templates, onChange, onEditPhoto }: Props) {
  const [skillInput, setSkillInput] = useState('');

  const updateField = <K extends keyof UpsertCvRequest>(key: K, value: UpsertCvRequest[K]) => {
    onChange({ ...draft, [key]: value });
  };

  const addSkill = () => {
    const tokens = skillInput
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean);
    if (tokens.length === 0) return;
    const merged = Array.from(new Set([...draft.profileData.skills, ...tokens]));
    onChange({ ...draft, profileData: { ...draft.profileData, skills: merged } });
    setSkillInput('');
  };

  const removeSkill = (idx: number) => {
    const next = draft.profileData.skills.filter((_, i) => i !== idx);
    onChange({ ...draft, profileData: { ...draft.profileData, skills: next } });
  };

  const addExperience = () => {
    onChange({
      ...draft,
      profileData: {
        ...draft.profileData,
        experiences: [
          ...draft.profileData.experiences,
          {
            company: '',
            role: '',
            location: '',
            startDate: '',
            endDate: 'Present',
            isCurrent: false,
            highlights: [''],
          },
        ],
      },
    });
  };

  const updateExperience = (idx: number, patch: Partial<UpsertCvRequest['profileData']['experiences'][number]>) => {
    const next = draft.profileData.experiences.map((e, i) => (i === idx ? { ...e, ...patch } : e));
    onChange({ ...draft, profileData: { ...draft.profileData, experiences: next } });
  };

  const removeExperience = (idx: number) => {
    const next = draft.profileData.experiences.filter((_, i) => i !== idx);
    onChange({ ...draft, profileData: { ...draft.profileData, experiences: next } });
  };

  const addEducation = () => {
    onChange({
      ...draft,
      profileData: {
        ...draft.profileData,
        educations: [
          ...draft.profileData.educations,
          { institution: '', degree: '', fieldOfStudy: '', startYear: '', endYear: '' },
        ],
      },
    });
  };

  const addProject = () => {
    onChange({
      ...draft,
      profileData: {
        ...draft.profileData,
        projects: [
          ...draft.profileData.projects,
          { name: '', description: '', url: '', technologies: [] },
        ],
      },
    });
  };

  const addCert = () => {
    onChange({
      ...draft,
      profileData: {
        ...draft.profileData,
        certifications: [
          ...draft.profileData.certifications,
          { name: '', issuer: '', year: '' },
        ],
      },
    });
  };

  return (
    <div className="space-y-5 no-print">
      {/* Template & Visibility */}
      <Card className="p-5 space-y-4">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
          <h3 className="text-sm font-bold">Template & Sharing</h3>
          <label className="inline-flex items-center gap-2 text-xs font-medium cursor-pointer">
            <input
              type="checkbox"
              checked={draft.isPublic}
              onChange={(e) => updateField('isPublic', e.target.checked)}
              className="h-4 w-4 rounded accent-[var(--ic-primary)]"
            />
            Public share link enabled (CV only — rating stays private)
          </label>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">CV Label</label>
            <input
              className={inputCls}
              value={draft.title}
              onChange={(e) => updateField('title', e.target.value)}
              placeholder="e.g., Senior Engineer CV 2026"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Selected Template</label>
            <select
              className={inputCls}
              value={draft.templateKey}
              onChange={(e) => updateField('templateKey', e.target.value)}
            >
              {templates.map((t) => (
                <option key={t.key} value={t.key}>
                  {t.name}
                </option>
              ))}
            </select>
          </div>
        </div>
      </Card>

      {/* Header & Contact */}
      <Card className="p-5 space-y-4">
        <div className="flex items-center gap-4">
          <div className="relative inline-block shrink-0 group">
            <div
              onClick={onEditPhoto}
              title="Click to change CV picture"
              className="h-18 w-18 rounded-full overflow-hidden border-2 border-[var(--ic-border)] bg-[var(--ic-surface-alt)] flex items-center justify-center cursor-pointer"
            >
              {draft.photoUrl ? (
                <img
                  src={draft.photoUrl}
                  alt={draft.fullName || 'Profile'}
                  referrerPolicy="no-referrer"
                  className="h-full w-full object-cover"
                />
              ) : (
                <Camera className="h-6 w-6 text-[var(--ic-muted)]" />
              )}
            </div>
            <button
              type="button"
              onClick={onEditPhoto}
              title="Edit picture"
              aria-label="Edit CV picture"
              className="absolute -bottom-1 -right-1 h-7 w-7 rounded-full bg-slate-900 text-white border-2 border-white shadow-md flex items-center justify-center hover:bg-sky-600 transition cursor-pointer"
            >
              <Pencil className="h-3.5 w-3.5" />
            </button>
          </div>
          <div>
            <h3 className="text-sm font-bold">Personal &amp; Contact Details</h3>
            <p className="text-xs text-[var(--ic-muted)]">Click the edit icon on the photo to change your picture.</p>
          </div>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Full Name</label>
            <input className={inputCls} value={draft.fullName} onChange={(e) => updateField('fullName', e.target.value)} />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Headline</label>
            <input className={inputCls} value={draft.headline} onChange={(e) => updateField('headline', e.target.value)} />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Email</label>
            <input className={inputCls} value={draft.email} onChange={(e) => updateField('email', e.target.value)} />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Phone</label>
            <input className={inputCls} value={draft.phone} onChange={(e) => updateField('phone', e.target.value)} />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Location</label>
            <input className={inputCls} value={draft.location} onChange={(e) => updateField('location', e.target.value)} />
          </div>
          <div>
            <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Portfolio / GitHub URL</label>
            <input className={inputCls} value={draft.websiteUrl} onChange={(e) => updateField('websiteUrl', e.target.value)} />
          </div>
        </div>

        <div>
          <label className="block text-xs font-medium text-[var(--ic-muted)] mb-1">Professional Summary</label>
          <textarea
            className={`${inputCls} min-h-24`}
            value={draft.summary}
            onChange={(e) => updateField('summary', e.target.value)}
            placeholder="3–4 crisp sentences highlighting experience, domain, and measurable impact..."
          />
        </div>
      </Card>

      {/* Experience */}
      <Card className="p-5 space-y-4">
        <div className="flex items-center justify-between">
          <h3 className="text-sm font-bold">Experience</h3>
          <Button type="button" variant="secondary" size="sm" onClick={addExperience}>
            <Plus className="h-3.5 w-3.5" /> Add Role
          </Button>
        </div>

        <div className="space-y-4">
          {draft.profileData.experiences.map((exp, idx) => (
            <div key={idx} className="rounded-lg border border-[var(--ic-border)] bg-[var(--ic-surface-alt)] p-4 space-y-3">
              <div className="flex items-center justify-between">
                <span className="text-xs font-bold text-[var(--ic-muted)]">Role #{idx + 1}</span>
                <button
                  type="button"
                  onClick={() => removeExperience(idx)}
                  className="text-xs text-rose-600 hover:text-rose-700 inline-flex items-center gap-1 cursor-pointer"
                >
                  <Trash2 className="h-3.5 w-3.5" /> Remove
                </button>
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                <input
                  className={inputCls}
                  placeholder="Role Title"
                  value={exp.role}
                  onChange={(e) => updateExperience(idx, { role: e.target.value })}
                />
                <input
                  className={inputCls}
                  placeholder="Company"
                  value={exp.company}
                  onChange={(e) => updateExperience(idx, { company: e.target.value })}
                />
                <input
                  className={inputCls}
                  placeholder="Start Date (e.g., Mar 2022)"
                  value={exp.startDate}
                  onChange={(e) => updateExperience(idx, { startDate: e.target.value })}
                />
                <input
                  className={inputCls}
                  placeholder="End Date (or Present)"
                  value={exp.endDate}
                  onChange={(e) => updateExperience(idx, { endDate: e.target.value, isCurrent: e.target.value.toLowerCase() === 'present' })}
                />
              </div>

              <div className="space-y-2">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-medium text-[var(--ic-muted)]">Impact Bullets</span>
                  <button
                    type="button"
                    onClick={() => updateExperience(idx, { highlights: [...exp.highlights, ''] })}
                    className="text-xs font-semibold text-[var(--ic-primary)] hover:underline cursor-pointer"
                  >
                    + Add Bullet
                  </button>
                </div>
                {exp.highlights.map((bullet, bIdx) => (
                  <div key={bIdx} className="flex gap-2">
                    <input
                      className={inputCls}
                      placeholder="Led X, achieving Y% improvement by doing Z..."
                      value={bullet}
                      onChange={(e) => {
                        const nextBullets = exp.highlights.map((h, i) => (i === bIdx ? e.target.value : h));
                        updateExperience(idx, { highlights: nextBullets });
                      }}
                    />
                    <button
                      type="button"
                      onClick={() =>
                        updateExperience(idx, { highlights: exp.highlights.filter((_, i) => i !== bIdx) })
                      }
                      className="px-2 text-rose-600 hover:bg-rose-50 rounded-lg cursor-pointer"
                      aria-label="Remove bullet"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  </div>
                ))}
              </div>
            </div>
          ))}
        </div>
      </Card>

      {/* Skills */}
      <Card className="p-5 space-y-3">
        <h3 className="text-sm font-bold">Skills</h3>
        <div className="flex gap-2">
          <input
            className={inputCls}
            value={skillInput}
            onChange={(e) => setSkillInput(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                addSkill();
              }
            }}
            placeholder="Add skills (comma-separated, e.g., C#, React, Azure)"
          />
          <Button type="button" variant="secondary" onClick={addSkill}>
            Add
          </Button>
        </div>
        <div className="flex flex-wrap gap-1.5">
          {draft.profileData.skills.map((skill, idx) => (
            <span
              key={idx}
              className="inline-flex items-center gap-1.5 rounded-full bg-[var(--ic-primary-soft)] text-[var(--ic-primary)] px-3 py-1 text-xs font-semibold"
            >
              {skill}
              <button type="button" onClick={() => removeSkill(idx)} className="hover:opacity-70 cursor-pointer">
                ×
              </button>
            </span>
          ))}
        </div>
      </Card>

      {/* Education, Projects, Certifications */}
      <Card className="p-5 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-bold">Education, Projects & Certifications</h3>
          <div className="flex flex-wrap gap-2">
            <Button type="button" variant="secondary" size="sm" onClick={addEducation}>
              <Plus className="h-3.5 w-3.5" /> Education
            </Button>
            <Button type="button" variant="secondary" size="sm" onClick={addProject}>
              <Plus className="h-3.5 w-3.5" /> Project
            </Button>
            <Button type="button" variant="secondary" size="sm" onClick={addCert}>
              <Plus className="h-3.5 w-3.5" /> Certification
            </Button>
          </div>
        </div>

        {draft.profileData.educations.map((ed, idx) => (
          <div key={idx} className="grid grid-cols-1 sm:grid-cols-3 gap-2 rounded-lg bg-[var(--ic-surface-alt)] p-3">
            <input
              className={inputCls}
              placeholder="Institution"
              value={ed.institution}
              onChange={(e) => {
                const next = draft.profileData.educations.map((item, i) =>
                  i === idx ? { ...item, institution: e.target.value } : item
                );
                onChange({ ...draft, profileData: { ...draft.profileData, educations: next } });
              }}
            />
            <input
              className={inputCls}
              placeholder="Degree / Field"
              value={ed.degree}
              onChange={(e) => {
                const next = draft.profileData.educations.map((item, i) =>
                  i === idx ? { ...item, degree: e.target.value } : item
                );
                onChange({ ...draft, profileData: { ...draft.profileData, educations: next } });
              }}
            />
            <div className="flex gap-2">
              <input
                className={inputCls}
                placeholder="Year (e.g., 2020)"
                value={ed.endYear}
                onChange={(e) => {
                  const next = draft.profileData.educations.map((item, i) =>
                    i === idx ? { ...item, endYear: e.target.value } : item
                  );
                  onChange({ ...draft, profileData: { ...draft.profileData, educations: next } });
                }}
              />
              <button
                type="button"
                className="px-2 text-rose-600 cursor-pointer"
                onClick={() =>
                  onChange({
                    ...draft,
                    profileData: {
                      ...draft.profileData,
                      educations: draft.profileData.educations.filter((_, i) => i !== idx),
                    },
                  })
                }
              >
                <Trash2 className="h-4 w-4" />
              </button>
            </div>
          </div>
        ))}

        {draft.profileData.projects.map((p, idx) => (
          <div key={idx} className="grid grid-cols-1 sm:grid-cols-2 gap-2 rounded-lg bg-[var(--ic-surface-alt)] p-3">
            <input
              className={inputCls}
              placeholder="Project Name"
              value={p.name}
              onChange={(e) => {
                const next = draft.profileData.projects.map((item, i) =>
                  i === idx ? { ...item, name: e.target.value } : item
                );
                onChange({ ...draft, profileData: { ...draft.profileData, projects: next } });
              }}
            />
            <div className="flex gap-2">
              <input
                className={inputCls}
                placeholder="Short impact description"
                value={p.description}
                onChange={(e) => {
                  const next = draft.profileData.projects.map((item, i) =>
                    i === idx ? { ...item, description: e.target.value } : item
                  );
                  onChange({ ...draft, profileData: { ...draft.profileData, projects: next } });
                }}
              />
              <button
                type="button"
                className="px-2 text-rose-600 cursor-pointer"
                onClick={() =>
                  onChange({
                    ...draft,
                    profileData: {
                      ...draft.profileData,
                      projects: draft.profileData.projects.filter((_, i) => i !== idx),
                    },
                  })
                }
              >
                <Trash2 className="h-4 w-4" />
              </button>
            </div>
          </div>
        ))}

        {draft.profileData.certifications.map((c, idx) => (
          <div key={idx} className="grid grid-cols-1 sm:grid-cols-3 gap-2 rounded-lg bg-[var(--ic-surface-alt)] p-3">
            <input
              className={inputCls}
              placeholder="Certification Name"
              value={c.name}
              onChange={(e) => {
                const next = draft.profileData.certifications.map((item, i) =>
                  i === idx ? { ...item, name: e.target.value } : item
                );
                onChange({ ...draft, profileData: { ...draft.profileData, certifications: next } });
              }}
            />
            <input
              className={inputCls}
              placeholder="Issuer"
              value={c.issuer}
              onChange={(e) => {
                const next = draft.profileData.certifications.map((item, i) =>
                  i === idx ? { ...item, issuer: e.target.value } : item
                );
                onChange({ ...draft, profileData: { ...draft.profileData, certifications: next } });
              }}
            />
            <div className="flex gap-2">
              <input
                className={inputCls}
                placeholder="Year"
                value={c.year}
                onChange={(e) => {
                  const next = draft.profileData.certifications.map((item, i) =>
                    i === idx ? { ...item, year: e.target.value } : item
                  );
                  onChange({ ...draft, profileData: { ...draft.profileData, certifications: next } });
                }}
              />
              <button
                type="button"
                className="px-2 text-rose-600 cursor-pointer"
                onClick={() =>
                  onChange({
                    ...draft,
                    profileData: {
                      ...draft.profileData,
                      certifications: draft.profileData.certifications.filter((_, i) => i !== idx),
                    },
                  })
                }
              >
                <Trash2 className="h-4 w-4" />
              </button>
            </div>
          </div>
        ))}
      </Card>
    </div>
  );
}
