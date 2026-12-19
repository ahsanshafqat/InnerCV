import { Award, Briefcase, Globe, GraduationCap, Linkedin, Mail, MapPin, Pencil, Phone, User, Wrench } from 'lucide-react';
import { useEffect, useState } from 'react';
import type { CvProfileData } from '../../types/cv';

export interface RenderableCv {
  templateKey: string;
  fullName: string;
  headline: string;
  email: string;
  phone: string;
  location: string;
  websiteUrl: string;
  linkedInUrl?: string | null;
  photoUrl?: string | null;
  summary: string;
  profileData: CvProfileData;
}

function getInitials(name: string): string {
  const parts = (name || 'CV').trim().split(/\s+/).filter(Boolean);
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0] ?? ''}${parts[parts.length - 1][0] ?? ''}`.toUpperCase();
}

function CvAvatar({
  photoUrl,
  fullName,
  className = 'h-20 w-20 rounded-full',
  fallbackClass = 'bg-slate-800 text-white',
  onEditPhoto,
}: {
  photoUrl?: string | null;
  fullName: string;
  className?: string;
  fallbackClass?: string;
  onEditPhoto?: () => void;
}) {
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    setFailed(false);
  }, [photoUrl]);

  const avatarContent =
    photoUrl && !failed ? (
      <img
        src={photoUrl}
        alt={fullName || 'Profile picture'}
        referrerPolicy="no-referrer"
        onError={() => setFailed(true)}
        className={`object-cover shrink-0 ${className}`}
      />
    ) : (
      <div
        aria-label={fullName || 'Profile initials'}
        className={`shrink-0 flex items-center justify-center font-bold text-xl select-none ${fallbackClass} ${className}`}
      >
        {getInitials(fullName)}
      </div>
    );

  if (!onEditPhoto) {
    return avatarContent;
  }

  return (
    <div className="relative inline-block shrink-0 group">
      <div onClick={onEditPhoto} className="cursor-pointer" title="Click to change CV picture">
        {avatarContent}
      </div>
      <button
        type="button"
        onClick={onEditPhoto}
        title="Upload or change picture"
        aria-label="Edit CV picture"
        className="no-print absolute -bottom-1 -right-1 h-7 w-7 rounded-full bg-slate-900 text-white border-2 border-white shadow-md flex items-center justify-center hover:bg-sky-600 transition cursor-pointer"
      >
        <Pencil className="h-3.5 w-3.5" />
      </button>
    </div>
  );
}

function ContactRow({ cv, light = false }: { cv: RenderableCv; light?: boolean }) {
  const cls = light ? 'text-slate-200' : 'text-slate-600';
  return (
    <div className={`flex flex-wrap gap-x-4 gap-y-1.5 text-xs ${cls}`}>
      {cv.email && (
        <span className="inline-flex items-center gap-1.5">
          <Mail className="h-3.5 w-3.5 shrink-0" />
          {cv.email}
        </span>
      )}
      {cv.phone && (
        <span className="inline-flex items-center gap-1.5">
          <Phone className="h-3.5 w-3.5 shrink-0" />
          {cv.phone}
        </span>
      )}
      {cv.location && (
        <span className="inline-flex items-center gap-1.5">
          <MapPin className="h-3.5 w-3.5 shrink-0" />
          {cv.location}
        </span>
      )}
      {cv.websiteUrl && (
        <span className="inline-flex items-center gap-1.5 break-all">
          <Globe className="h-3.5 w-3.5 shrink-0" />
          {cv.websiteUrl.replace(/^https?:\/\//i, '')}
        </span>
      )}
      {cv.linkedInUrl && (
        <span className="inline-flex items-center gap-1.5 break-all">
          <Linkedin className="h-3.5 w-3.5 shrink-0" />
          {cv.linkedInUrl.replace(/^https?:\/\/(www\.)?/i, '')}
        </span>
      )}
    </div>
  );
}

function ExecutiveClassicTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-slate-900 rounded-xl border border-slate-200 shadow-md p-6 sm:p-10 space-y-6">
      <header className="border-b-2 border-slate-900 pb-4 flex flex-col sm:flex-row sm:items-center gap-4 justify-between">
        <div className="min-w-0 flex-1">
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-slate-950">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sm sm:text-base font-medium text-slate-700 mt-1">{cv.headline}</p>}
          <div className="mt-3">
            <ContactRow cv={cv} />
          </div>
        </div>
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-xl border-2 border-slate-200 shadow-xs"
          fallbackClass="bg-slate-900 text-white"
          onEditPhoto={onEditPhoto}
        />
      </header>

      {cv.summary && (
        <section>
          <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1 mb-2">
            Professional Summary
          </h2>
          <p className="text-sm leading-relaxed text-slate-700">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="space-y-4">
          <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1">
            Experience
          </h2>
          {experiences.map((exp, idx) => (
            <div key={idx} className="space-y-1.5">
              <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                <h3 className="text-sm font-bold text-slate-900">
                  {exp.role} <span className="font-normal text-slate-600">— {exp.company}</span>
                </h3>
                <span className="text-xs font-medium text-slate-500">
                  {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                  {exp.location ? ` · ${exp.location}` : ''}
                </span>
              </div>
              {exp.highlights.length > 0 && (
                <ul className="list-disc pl-5 space-y-1 text-sm text-slate-700">
                  {exp.highlights.map((h, i) => (
                    <li key={i} className="leading-relaxed">{h}</li>
                  ))}
                </ul>
              )}
            </div>
          ))}
        </section>
      )}

      {skills.length > 0 && (
        <section>
          <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1 mb-2.5">
            Core Skills
          </h2>
          <p className="text-sm text-slate-700 leading-relaxed">{skills.join(' · ')}</p>
        </section>
      )}

      {projects.length > 0 && (
        <section className="space-y-2.5">
          <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1">
            Selected Projects
          </h2>
          {projects.map((p, idx) => (
            <div key={idx}>
              <div className="flex flex-wrap items-baseline justify-between gap-2">
                <h3 className="text-sm font-semibold text-slate-900">{p.name}</h3>
                {p.technologies.length > 0 && (
                  <span className="text-xs text-slate-500">{p.technologies.join(', ')}</span>
                )}
              </div>
              <p className="text-sm text-slate-700 mt-0.5">{p.description}</p>
            </div>
          ))}
        </section>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-6">
        {educations.length > 0 && (
          <section className="space-y-2">
            <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1">
              Education
            </h2>
            {educations.map((ed, idx) => (
              <div key={idx} className="text-sm">
                <p className="font-semibold text-slate-900">{ed.institution}</p>
                <p className="text-slate-700">
                  {[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}
                </p>
                {(ed.startYear || ed.endYear) && (
                  <p className="text-xs text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</p>
                )}
              </div>
            ))}
          </section>
        )}

        {(certifications.length > 0 || languages.length > 0) && (
          <section className="space-y-3">
            {certifications.length > 0 && (
              <div>
                <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1 mb-2">
                  Certifications
                </h2>
                <ul className="space-y-1 text-sm text-slate-700">
                  {certifications.map((c, idx) => (
                    <li key={idx}>
                      <span className="font-medium text-slate-900">{c.name}</span>
                      {c.issuer ? ` — ${c.issuer}` : ''} {c.year ? `(${c.year})` : ''}
                    </li>
                  ))}
                </ul>
              </div>
            )}
            {languages.length > 0 && (
              <div>
                <h2 className="text-xs font-bold uppercase tracking-widest text-slate-900 border-b border-slate-200 pb-1 mb-1.5">
                  Languages
                </h2>
                <p className="text-sm text-slate-700">{languages.join(', ')}</p>
              </div>
            )}
          </section>
        )}
      </div>
    </article>
  );
}

function ModernSplitTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-slate-900 rounded-xl border border-slate-200 shadow-md overflow-hidden">
      <div className="bg-gradient-to-r from-sky-800 to-sky-600 text-white p-6 sm:p-8 flex flex-col sm:flex-row sm:items-center gap-5">
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-full ring-4 ring-white/25 shadow-md"
          fallbackClass="bg-sky-950/60 text-white"
          onEditPhoto={onEditPhoto}
        />
        <div className="min-w-0 flex-1">
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sky-100 text-sm sm:text-base mt-1">{cv.headline}</p>}
          <div className="mt-3">
            <ContactRow cv={cv} light />
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-12">
        <aside className="md:col-span-4 bg-slate-50 p-6 space-y-6 border-b md:border-b-0 md:border-r border-slate-200">
          {skills.length > 0 && (
            <section>
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700 mb-3">Skills</h2>
              <div className="flex flex-wrap gap-1.5">
                {skills.map((s, idx) => (
                  <span key={idx} className="rounded-md bg-white border border-sky-200 px-2.5 py-1 text-xs font-medium text-slate-800">
                    {s}
                  </span>
                ))}
              </div>
            </section>
          )}

          {educations.length > 0 && (
            <section className="space-y-3">
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700">Education</h2>
              {educations.map((ed, idx) => (
                <div key={idx} className="text-xs space-y-0.5">
                  <p className="font-bold text-slate-900">{ed.institution}</p>
                  <p className="text-slate-700">{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(' in ')}</p>
                  {(ed.startYear || ed.endYear) && (
                    <p className="text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</p>
                  )}
                </div>
              ))}
            </section>
          )}

          {certifications.length > 0 && (
            <section className="space-y-2">
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700">Certifications</h2>
              {certifications.map((c, idx) => (
                <div key={idx} className="flex items-start gap-2 text-xs text-slate-700">
                  <Award className="h-3.5 w-3.5 text-sky-600 shrink-0 mt-0.5" />
                  <div>
                    <p className="font-semibold text-slate-900">{c.name}</p>
                    <p className="text-slate-500">{[c.issuer, c.year].filter(Boolean).join(' · ')}</p>
                  </div>
                </div>
              ))}
            </section>
          )}

          {languages.length > 0 && (
            <section>
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700 mb-1.5">Languages</h2>
              <p className="text-xs text-slate-700">{languages.join(' · ')}</p>
            </section>
          )}
        </aside>

        <main className="md:col-span-8 p-6 sm:p-8 space-y-6">
          {cv.summary && (
            <section>
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700 mb-2">Profile</h2>
              <p className="text-sm leading-relaxed text-slate-700">{cv.summary}</p>
            </section>
          )}

          {experiences.length > 0 && (
            <section className="space-y-5">
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700">Work Experience</h2>
              {experiences.map((exp, idx) => (
                <div key={idx} className="relative pl-4 border-l-2 border-sky-200 space-y-1.5">
                  <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                    <h3 className="text-sm font-bold text-slate-900">{exp.role}</h3>
                    <span className="text-xs font-medium text-sky-700">
                      {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                    </span>
                  </div>
                  <p className="text-xs font-semibold text-slate-600">
                    {exp.company}{exp.location ? ` · ${exp.location}` : ''}
                  </p>
                  {exp.highlights.length > 0 && (
                    <ul className="list-disc pl-4 space-y-1 text-sm text-slate-700">
                      {exp.highlights.map((h, i) => (
                        <li key={i}>{h}</li>
                      ))}
                    </ul>
                  )}
                </div>
              ))}
            </section>
          )}

          {projects.length > 0 && (
            <section className="space-y-3">
              <h2 className="text-xs font-bold uppercase tracking-wider text-sky-700">Projects</h2>
              {projects.map((p, idx) => (
                <div key={idx} className="rounded-lg border border-slate-200 p-3.5">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <h3 className="text-sm font-bold text-slate-900">{p.name}</h3>
                    <div className="flex flex-wrap gap-1">
                      {p.technologies.map((t, ti) => (
                        <span key={ti} className="rounded bg-sky-50 px-2 py-0.5 text-[11px] font-medium text-sky-800">
                          {t}
                        </span>
                      ))}
                    </div>
                  </div>
                  <p className="text-sm text-slate-700 mt-1">{p.description}</p>
                </div>
              ))}
            </section>
          )}
        </main>
      </div>
    </article>
  );
}

function MinimalEditorialTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-slate-900 rounded-xl border border-slate-200 shadow-md p-6 sm:p-11 space-y-7">
      <header className="flex flex-col sm:flex-row sm:items-center justify-between gap-5">
        <div className="space-y-2 min-w-0 flex-1">
          <p className="text-xs font-semibold uppercase tracking-[0.25em] text-teal-700">Curriculum Vitae</p>
          <h1 className="text-3xl sm:text-4xl font-light tracking-tight text-slate-950">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-base text-slate-600">{cv.headline}</p>}
          <div className="pt-2">
            <ContactRow cv={cv} />
          </div>
        </div>
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-full border-2 border-teal-200 shadow-xs"
          fallbackClass="bg-teal-700 text-white"
          onEditPhoto={onEditPhoto}
        />
      </header>

      {cv.summary && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-semibold uppercase tracking-widest text-teal-700">About</h2>
          <p className="sm:col-span-9 text-sm leading-relaxed text-slate-700">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-semibold uppercase tracking-widest text-teal-700">Experience</h2>
          <div className="sm:col-span-9 space-y-5">
            {experiences.map((exp, idx) => (
              <div key={idx} className="space-y-1">
                <div className="flex flex-wrap justify-between gap-1">
                  <h3 className="text-sm font-semibold text-slate-950">
                    {exp.role} · <span className="text-slate-600 font-normal">{exp.company}</span>
                  </h3>
                  <span className="text-xs text-slate-500">
                    {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                  </span>
                </div>
                <ul className="space-y-1 text-sm text-slate-700 pt-1">
                  {exp.highlights.map((h, i) => (
                    <li key={i} className="flex gap-2">
                      <span className="text-teal-600">—</span>
                      <span>{h}</span>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </section>
      )}

      {skills.length > 0 && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-semibold uppercase tracking-widest text-teal-700">Capabilities</h2>
          <div className="sm:col-span-9 flex flex-wrap gap-2">
            {skills.map((s, idx) => (
              <span key={idx} className="rounded-full bg-teal-50 px-3 py-1 text-xs font-medium text-teal-900">
                {s}
              </span>
            ))}
          </div>
        </section>
      )}

      {(educations.length > 0 || projects.length > 0 || certifications.length > 0) && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-semibold uppercase tracking-widest text-teal-700">Background</h2>
          <div className="sm:col-span-9 space-y-4">
            {educations.map((ed, idx) => (
              <div key={idx} className="text-sm">
                <span className="font-semibold text-slate-900">{ed.institution}</span> —{' '}
                <span className="text-slate-700">{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}</span>{' '}
                <span className="text-xs text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join('–')}</span>
              </div>
            ))}
            {projects.map((p, idx) => (
              <div key={idx} className="text-sm">
                <span className="font-semibold text-slate-900">{p.name}:</span>{' '}
                <span className="text-slate-700">{p.description}</span>
              </div>
            ))}
            {certifications.map((c, idx) => (
              <div key={idx} className="text-sm text-slate-700">
                <span className="font-semibold text-slate-900">{c.name}</span> ({c.issuer}{c.year ? `, ${c.year}` : ''})
              </div>
            ))}
          </div>
        </section>
      )}
    </article>
  );
}

function TechGridTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-slate-900 rounded-xl border border-slate-200 shadow-md p-6 sm:p-9 space-y-6">
      <header className="rounded-xl bg-slate-950 text-white p-6 space-y-3">
        <div className="flex flex-col sm:flex-row sm:items-center gap-4">
          <CvAvatar
            photoUrl={cv.photoUrl}
            fullName={cv.fullName}
            className="h-20 w-20 rounded-xl ring-2 ring-indigo-400/50"
            fallbackClass="bg-indigo-900 text-indigo-100"
            onEditPhoto={onEditPhoto}
          />
          <div className="flex-1 min-w-0">
            <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-2">
              <h1 className="text-2xl sm:text-3xl font-bold font-mono tracking-tight">{cv.fullName || 'Your Name'}</h1>
              <span className="self-start rounded-md bg-indigo-500/20 border border-indigo-400/40 px-3 py-1 text-xs font-mono text-indigo-200">
                OPEN TO IMPACT
              </span>
            </div>
            {cv.headline && <p className="text-indigo-300 text-sm mt-1">{cv.headline}</p>}
          </div>
        </div>
        <div className="pt-1">
          <ContactRow cv={cv} light />
        </div>
      </header>

      {skills.length > 0 && (
        <section className="rounded-lg bg-indigo-50/70 border border-indigo-100 p-4">
          <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-800 mb-2.5">
            &gt; Technical Stack
          </h2>
          <div className="flex flex-wrap gap-1.5">
            {skills.map((s, idx) => (
              <span key={idx} className="rounded bg-white border border-indigo-200 px-2.5 py-0.5 text-xs font-mono font-medium text-indigo-950">
                {s}
              </span>
            ))}
          </div>
        </section>
      )}

      {cv.summary && (
        <section>
          <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-700 mb-1.5">&gt; Summary</h2>
          <p className="text-sm leading-relaxed text-slate-700">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="space-y-4">
          <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-700">&gt; Engineering Experience</h2>
          {experiences.map((exp, idx) => (
            <div key={idx} className="rounded-lg border border-slate-200 p-4 space-y-2">
              <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-1">
                <h3 className="text-sm font-bold text-slate-950">
                  {exp.role} <span className="text-indigo-700">@ {exp.company}</span>
                </h3>
                <span className="text-xs font-mono text-slate-500">
                  {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' -> ')}
                </span>
              </div>
              <ul className="list-disc pl-5 space-y-1 text-sm text-slate-700">
                {exp.highlights.map((h, i) => (
                  <li key={i}>{h}</li>
                ))}
              </ul>
            </div>
          ))}
        </section>
      )}

      {projects.length > 0 && (
        <section className="space-y-2.5">
          <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-700">&gt; Projects</h2>
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            {projects.map((p, idx) => (
              <div key={idx} className="rounded-lg border border-slate-200 p-3.5 space-y-1.5">
                <h3 className="text-sm font-bold text-slate-900">{p.name}</h3>
                <p className="text-xs text-slate-700 leading-relaxed">{p.description}</p>
                {p.technologies.length > 0 && (
                  <div className="flex flex-wrap gap-1 pt-1">
                    {p.technologies.map((t, ti) => (
                      <span key={ti} className="rounded bg-slate-100 px-1.5 py-0.5 text-[11px] font-mono text-slate-700">
                        {t}
                      </span>
                    ))}
                  </div>
                )}
              </div>
            ))}
          </div>
        </section>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-2 border-t border-slate-200">
        {educations.length > 0 && (
          <div>
            <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-700 mb-2">&gt; Education</h2>
            {educations.map((ed, idx) => (
              <div key={idx} className="text-xs text-slate-700 mb-1.5">
                <p className="font-bold text-slate-900">{ed.institution}</p>
                <p>{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(' · ')} ({[ed.startYear, ed.endYear].filter(Boolean).join('–')})</p>
              </div>
            ))}
          </div>
        )}
        {certifications.length > 0 && (
          <div>
            <h2 className="text-xs font-mono font-bold uppercase tracking-wider text-indigo-700 mb-2">&gt; Certifications</h2>
            {certifications.map((c, idx) => (
              <p key={idx} className="text-xs text-slate-700 mb-1">
                <span className="font-bold text-slate-900">{c.name}</span> — {c.issuer} {c.year}
              </p>
            ))}
          </div>
        )}
      </div>
    </article>
  );
}

/* =========================================================
   7 New Templates Inspired by C:\Users\ahsan\Downloads\CV in New Formate
   ========================================================= */

function NavySidebarColumn({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { skills, certifications, languages } = cv.profileData;
  return (
    <aside className="md:col-span-4 bg-[#00315C] text-white p-6 space-y-5">
      <div className="flex flex-col items-center text-center space-y-3">
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-24 w-24 rounded-full ring-4 ring-white/20 shadow-md"
          fallbackClass="bg-[#003D73] text-white"
          onEditPhoto={onEditPhoto}
        />
        <div>
          <h1 className="text-xl font-bold tracking-tight leading-snug">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-xs text-sky-200 mt-1 leading-relaxed">{cv.headline}</p>}
        </div>
      </div>

      <section className="space-y-2">
        <h2 className="bg-[#003D73] -mx-6 px-6 py-1.5 text-[11px] font-bold uppercase tracking-widest text-white">
          Personal Info
        </h2>
        <div className="space-y-2 text-xs text-slate-100 pt-1">
          {cv.location && (
            <div>
              <p className="text-[10px] font-bold uppercase text-sky-300">Location</p>
              <p>{cv.location}</p>
            </div>
          )}
          {cv.phone && (
            <div>
              <p className="text-[10px] font-bold uppercase text-sky-300">Phone</p>
              <p>{cv.phone}</p>
            </div>
          )}
          {cv.email && (
            <div>
              <p className="text-[10px] font-bold uppercase text-sky-300">E-mail</p>
              <p className="break-all">{cv.email}</p>
            </div>
          )}
          {cv.linkedInUrl && (
            <div>
              <p className="text-[10px] font-bold uppercase text-sky-300">LinkedIn</p>
              <p className="break-all">{cv.linkedInUrl.replace(/^https?:\/\/(www\.)?/i, '')}</p>
            </div>
          )}
          {cv.websiteUrl && (
            <div>
              <p className="text-[10px] font-bold uppercase text-sky-300">Portfolio</p>
              <p className="break-all">{cv.websiteUrl.replace(/^https?:\/\//i, '')}</p>
            </div>
          )}
        </div>
      </section>

      {skills.length > 0 && (
        <section className="space-y-2">
          <h2 className="bg-[#003D73] -mx-6 px-6 py-1.5 text-[11px] font-bold uppercase tracking-widest text-white">
            Skills
          </h2>
          <ul className="space-y-1.5 pt-1 text-xs text-slate-100">
            {skills.map((s, idx) => (
              <li key={idx} className="flex items-center justify-between gap-2">
                <span>{s}</span>
                <span className="h-1.5 w-14 rounded-full bg-white/20 overflow-hidden shrink-0">
                  <span className="block h-full bg-sky-300 rounded-full" style={{ width: `${Math.max(68, 96 - (idx % 4) * 8)}%` }} />
                </span>
              </li>
            ))}
          </ul>
        </section>
      )}

      {certifications.length > 0 && (
        <section className="space-y-2">
          <h2 className="bg-[#003D73] -mx-6 px-6 py-1.5 text-[11px] font-bold uppercase tracking-widest text-white">
            Certifications
          </h2>
          <div className="space-y-2 pt-1 text-xs text-slate-100">
            {certifications.map((c, idx) => (
              <div key={idx}>
                <p className="font-semibold">{c.name}</p>
                <p className="text-[11px] text-sky-200">{[c.issuer, c.year].filter(Boolean).join(' · ')}</p>
              </div>
            ))}
          </div>
        </section>
      )}

      {languages.length > 0 && (
        <section className="space-y-2">
          <h2 className="bg-[#003D73] -mx-6 px-6 py-1.5 text-[11px] font-bold uppercase tracking-widest text-white">
            Languages
          </h2>
          <ul className="space-y-1 pt-1 text-xs text-slate-100">
            {languages.map((l, idx) => (
              <li key={idx}>{l}</li>
            ))}
          </ul>
        </section>
      )}
    </aside>
  );
}

function NavyMainColumn({ cv }: { cv: RenderableCv }) {
  const { experiences, educations, projects } = cv.profileData;
  return (
    <main className="md:col-span-8 p-6 sm:p-8 space-y-6 text-[#343434]">
      {cv.summary && (
        <section>
          <p className="text-sm leading-relaxed text-[#343434]">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="space-y-4">
          <h2 className="text-sm font-bold uppercase tracking-wider text-[#003D73] border-y border-[#D5D6D6] py-1.5">
            Experience
          </h2>
          {experiences.map((exp, idx) => (
            <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-2">
              <div className="sm:col-span-3 text-xs font-semibold text-slate-500 pt-0.5">
                {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
              </div>
              <div className="sm:col-span-9 space-y-1">
                <h3 className="text-sm font-bold text-slate-900">{exp.role}</h3>
                <p className="text-xs italic text-slate-600">
                  {exp.company}{exp.location ? `, ${exp.location}` : ''}
                </p>
                {exp.highlights.length > 0 && (
                  <ul className="list-disc pl-4 space-y-1 text-xs sm:text-sm text-[#343434] pt-1">
                    {exp.highlights.map((h, i) => (
                      <li key={i} className="leading-relaxed">{h}</li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          ))}
        </section>
      )}

      {educations.length > 0 && (
        <section className="space-y-3">
          <h2 className="text-sm font-bold uppercase tracking-wider text-[#003D73] border-y border-[#D5D6D6] py-1.5">
            Education
          </h2>
          {educations.map((ed, idx) => (
            <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-2 text-sm">
              <div className="sm:col-span-3 text-xs font-semibold text-slate-500 pt-0.5">
                {[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}
              </div>
              <div className="sm:col-span-9">
                <p className="font-bold text-slate-900">{ed.institution}</p>
                <p className="text-xs sm:text-sm text-[#343434]">
                  {[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}
                </p>
              </div>
            </div>
          ))}
        </section>
      )}

      {projects.length > 0 && (
        <section className="space-y-3">
          <h2 className="text-sm font-bold uppercase tracking-wider text-[#003D73] border-y border-[#D5D6D6] py-1.5">
            Projects
          </h2>
          {projects.map((p, idx) => (
            <div key={idx} className="space-y-0.5">
              <h3 className="text-sm font-bold text-slate-900">{p.name}</h3>
              <p className="text-xs sm:text-sm text-[#343434]">{p.description}</p>
            </div>
          ))}
        </section>
      )}
    </main>
  );
}

/** Template 5 — Navy Cascade (inspired by CV 3: #00315C left sidebar + #003D73 headings) */
function NavyCascadeTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  return (
    <article className="cv-print-sheet bg-white rounded-xl border border-slate-200 shadow-md overflow-hidden grid grid-cols-1 md:grid-cols-12">
      <NavySidebarColumn cv={cv} onEditPhoto={onEditPhoto} />
      <NavyMainColumn cv={cv} />
    </article>
  );
}

/** Template 6 — Navy Right Sidebar (inspired by CV 8: wide white left body + #00315C right sidebar) */
function NavyMirrorTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  return (
    <article className="cv-print-sheet bg-white rounded-xl border border-slate-200 shadow-md overflow-hidden grid grid-cols-1 md:grid-cols-12">
      <NavyMainColumn cv={cv} />
      <NavySidebarColumn cv={cv} onEditPhoto={onEditPhoto} />
    </article>
  );
}

/** Template 7 — Charcoal & Mist (inspired by CV 6: #373D48 charcoal banner + #F4F4F4 mist sidebar) */
function CharcoalMistTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-[#343434] rounded-xl border border-slate-200 shadow-md overflow-hidden">
      <header className="bg-[#373D48] text-white p-6 sm:p-8 flex flex-col sm:flex-row sm:items-center gap-5">
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-lg ring-2 ring-white/25"
          fallbackClass="bg-slate-700 text-white"
          onEditPhoto={onEditPhoto}
        />
        <div className="min-w-0 flex-1">
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sm sm:text-base text-slate-300 mt-1">{cv.headline}</p>}
          <div className="mt-3">
            <ContactRow cv={cv} light />
          </div>
        </div>
      </header>

      <div className="grid grid-cols-1 md:grid-cols-12">
        <main className="md:col-span-8 p-6 sm:p-8 space-y-6">
          {cv.summary && (
            <section>
              <p className="text-sm leading-relaxed text-[#343434]">{cv.summary}</p>
            </section>
          )}

          {experiences.length > 0 && (
            <section className="space-y-4">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] border-t border-[#D5D6D6] pt-3">
                Experience
              </h2>
              {experiences.map((exp, idx) => (
                <div key={idx} className="space-y-1">
                  <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                    <h3 className="text-sm font-bold text-slate-900">{exp.role}</h3>
                    <span className="text-xs font-medium text-slate-500">
                      {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                    </span>
                  </div>
                  <p className="text-xs font-semibold text-[#373D48]">
                    {exp.company}{exp.location ? ` · ${exp.location}` : ''}
                  </p>
                  {exp.highlights.length > 0 && (
                    <ul className="list-disc pl-5 space-y-1 text-xs sm:text-sm text-[#343434] pt-1">
                      {exp.highlights.map((h, i) => (
                        <li key={i}>{h}</li>
                      ))}
                    </ul>
                  )}
                </div>
              ))}
            </section>
          )}

          {educations.length > 0 && (
            <section className="space-y-3">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] border-t border-[#D5D6D6] pt-3">
                Education
              </h2>
              {educations.map((ed, idx) => (
                <div key={idx} className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5 text-sm">
                  <div>
                    <p className="font-bold text-slate-900">{ed.institution}</p>
                    <p className="text-xs sm:text-sm text-[#343434]">{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}</p>
                  </div>
                  <span className="text-xs text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</span>
                </div>
              ))}
            </section>
          )}

          {projects.length > 0 && (
            <section className="space-y-2.5">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] border-t border-[#D5D6D6] pt-3">
                Projects
              </h2>
              {projects.map((p, idx) => (
                <div key={idx}>
                  <p className="text-sm font-bold text-slate-900">{p.name}</p>
                  <p className="text-xs sm:text-sm text-[#343434]">{p.description}</p>
                </div>
              ))}
            </section>
          )}
        </main>

        <aside className="md:col-span-4 bg-[#F4F4F4] p-6 space-y-6 border-t md:border-t-0 md:border-l border-[#E2E4E8]">
          {skills.length > 0 && (
            <section className="space-y-2.5">
              <h2 className="text-xs font-bold uppercase tracking-wider text-[#373D48] border-b border-[#D5D6D6] pb-1.5">
                Skills
              </h2>
              <div className="space-y-2">
                {skills.map((s, idx) => (
                  <div key={idx} className="space-y-1">
                    <p className="text-xs font-semibold text-slate-800">{s}</p>
                    <div className="h-1.5 w-full rounded-full bg-slate-300/80 overflow-hidden">
                      <div className="h-full bg-[#373D48] rounded-full" style={{ width: `${Math.max(70, 95 - (idx % 4) * 7)}%` }} />
                    </div>
                  </div>
                ))}
              </div>
            </section>
          )}

          {certifications.length > 0 && (
            <section className="space-y-2">
              <h2 className="text-xs font-bold uppercase tracking-wider text-[#373D48] border-b border-[#D5D6D6] pb-1.5">
                Certifications
              </h2>
              {certifications.map((c, idx) => (
                <div key={idx} className="text-xs">
                  <p className="font-bold text-slate-900">{c.name}</p>
                  <p className="text-slate-600">{[c.issuer, c.year].filter(Boolean).join(' · ')}</p>
                </div>
              ))}
            </section>
          )}

          {languages.length > 0 && (
            <section className="space-y-1.5">
              <h2 className="text-xs font-bold uppercase tracking-wider text-[#373D48] border-b border-[#D5D6D6] pb-1.5">
                Languages
              </h2>
              <p className="text-xs text-slate-700">{languages.join(' · ')}</p>
            </section>
          )}
        </aside>
      </div>
    </article>
  );
}

/** Template 8 — Charcoal Timeline (inspired by CV 7 & 10: #373D48 banner + vertical #D7D7D7 icon timeline) */
function TimelineProTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-[#343434] rounded-xl border border-slate-200 shadow-md overflow-hidden">
      <header className="bg-[#373D48] text-white p-6 sm:p-8 flex flex-col sm:flex-row sm:items-center justify-between gap-5">
        <div className="space-y-1.5 min-w-0 flex-1">
          <h1 className="text-2xl sm:text-3xl font-bold tracking-tight">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sm text-slate-300">{cv.headline}</p>}
          <div className="pt-2">
            <ContactRow cv={cv} light />
          </div>
        </div>
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-full ring-4 ring-white/20"
          fallbackClass="bg-slate-600 text-white"
          onEditPhoto={onEditPhoto}
        />
      </header>

      <div className="p-6 sm:p-9 space-y-6">
        {cv.summary && (
          <section className="flex gap-4">
            <div className="flex flex-col items-center">
              <span className="h-8 w-8 rounded-full bg-[#373D48] text-white flex items-center justify-center shrink-0">
                <User className="h-4 w-4" />
              </span>
              <span className="w-0.5 flex-1 bg-[#D7D7D7] mt-2" />
            </div>
            <div className="pb-4 flex-1">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] mb-1.5">Summary</h2>
              <p className="text-sm leading-relaxed text-[#343434]">{cv.summary}</p>
            </div>
          </section>
        )}

        {experiences.length > 0 && (
          <section className="flex gap-4">
            <div className="flex flex-col items-center">
              <span className="h-8 w-8 rounded-full bg-[#373D48] text-white flex items-center justify-center shrink-0">
                <Briefcase className="h-4 w-4" />
              </span>
              <span className="w-0.5 flex-1 bg-[#D7D7D7] mt-2" />
            </div>
            <div className="pb-4 flex-1 space-y-4">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48]">Experience</h2>
              {experiences.map((exp, idx) => (
                <div key={idx} className="relative pl-4 border-l-2 border-[#D7D7D7] space-y-1">
                  <span className="h-2.5 w-2.5 rounded-full bg-[#373D48] absolute -left-[6px] top-1.5" />
                  <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                    <h3 className="text-sm font-bold text-slate-900">
                      {exp.role} <span className="font-normal text-slate-600">· {exp.company}</span>
                    </h3>
                    <span className="text-xs font-semibold text-slate-500">
                      {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                    </span>
                  </div>
                  {exp.highlights.length > 0 && (
                    <ul className="list-disc pl-4 space-y-1 text-xs sm:text-sm text-[#343434]">
                      {exp.highlights.map((h, i) => (
                        <li key={i}>{h}</li>
                      ))}
                    </ul>
                  )}
                </div>
              ))}
            </div>
          </section>
        )}

        {educations.length > 0 && (
          <section className="flex gap-4">
            <div className="flex flex-col items-center">
              <span className="h-8 w-8 rounded-full bg-[#373D48] text-white flex items-center justify-center shrink-0">
                <GraduationCap className="h-4 w-4" />
              </span>
              <span className="w-0.5 flex-1 bg-[#D7D7D7] mt-2" />
            </div>
            <div className="pb-4 flex-1 space-y-2.5">
              <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48]">Education</h2>
              {educations.map((ed, idx) => (
                <div key={idx} className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5 text-sm">
                  <div>
                    <p className="font-bold text-slate-900">{ed.institution}</p>
                    <p className="text-xs sm:text-sm text-[#343434]">{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}</p>
                  </div>
                  <span className="text-xs text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</span>
                </div>
              ))}
            </div>
          </section>
        )}

        {(skills.length > 0 || certifications.length > 0 || projects.length > 0) && (
          <section className="flex gap-4">
            <div className="flex flex-col items-center">
              <span className="h-8 w-8 rounded-full bg-[#373D48] text-white flex items-center justify-center shrink-0">
                <Wrench className="h-4 w-4" />
              </span>
            </div>
            <div className="flex-1 space-y-4">
              {skills.length > 0 && (
                <div>
                  <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] mb-2">Skills</h2>
                  <div className="flex flex-wrap gap-1.5">
                    {skills.map((s, idx) => (
                      <span key={idx} className="rounded bg-slate-100 border border-slate-300 px-2.5 py-0.5 text-xs font-medium text-[#373D48]">
                        {s}
                      </span>
                    ))}
                  </div>
                </div>
              )}
              {certifications.length > 0 && (
                <div>
                  <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] mb-1.5">Certifications</h2>
                  <ul className="space-y-1 text-xs sm:text-sm">
                    {certifications.map((c, idx) => (
                      <li key={idx}>
                        <span className="font-semibold text-slate-900">{c.name}</span>
                        {c.issuer ? ` — ${c.issuer}` : ''} {c.year ? `(${c.year})` : ''}
                      </li>
                    ))}
                  </ul>
                </div>
              )}
              {projects.length > 0 && (
                <div>
                  <h2 className="text-sm font-bold uppercase tracking-wider text-[#373D48] mb-1.5">Projects</h2>
                  {projects.map((p, idx) => (
                    <p key={idx} className="text-xs sm:text-sm mb-1">
                      <span className="font-semibold text-slate-900">{p.name}:</span> {p.description}
                    </p>
                  ))}
                </div>
              )}
            </div>
          </section>
        )}
      </div>
    </article>
  );
}

/** Template 9 — Chronological Rail (inspired by CV 11 & 18: #002E58 Royal Navy with crisp left date/info rail) */
function ChronoNavyTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-[#343434] rounded-xl border border-slate-200 shadow-md p-6 sm:p-10 space-y-6">
      <header className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b-2 border-[#002E58] pb-5">
        <div className="min-w-0 flex-1">
          <h1 className="text-3xl sm:text-4xl font-bold tracking-tight text-[#002E58]">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sm sm:text-base font-medium text-slate-600 mt-1">{cv.headline}</p>}
          <div className="mt-3">
            <ContactRow cv={cv} />
          </div>
        </div>
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-full border-2 border-[#002E58]/30"
          fallbackClass="bg-[#002E58] text-white"
          onEditPhoto={onEditPhoto}
        />
      </header>

      {cv.summary && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3">
          <h2 className="sm:col-span-3 text-xs font-bold uppercase tracking-widest text-[#002E58] pt-0.5">Summary</h2>
          <p className="sm:col-span-9 text-sm leading-relaxed text-[#343434]">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="space-y-4 border-t border-slate-200 pt-5">
          <h2 className="text-xs font-bold uppercase tracking-widest text-[#002E58]">Work Experience</h2>
          {experiences.map((exp, idx) => (
            <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-3">
              <div className="sm:col-span-3 text-xs font-semibold text-[#002E58]/80 space-y-0.5">
                <p>{[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}</p>
                {exp.location && <p className="font-normal text-slate-500">{exp.location}</p>}
              </div>
              <div className="sm:col-span-9 space-y-1 border-l border-slate-200 sm:pl-4">
                <h3 className="text-sm font-bold text-slate-950">{exp.role}</h3>
                <p className="text-xs font-semibold text-[#002E58]">{exp.company}</p>
                {exp.highlights.length > 0 && (
                  <ul className="list-disc pl-4 space-y-1 text-xs sm:text-sm text-[#343434] pt-1">
                    {exp.highlights.map((h, i) => (
                      <li key={i}>{h}</li>
                    ))}
                  </ul>
                )}
              </div>
            </div>
          ))}
        </section>
      )}

      {educations.length > 0 && (
        <section className="space-y-3 border-t border-slate-200 pt-5">
          <h2 className="text-xs font-bold uppercase tracking-widest text-[#002E58]">Education</h2>
          {educations.map((ed, idx) => (
            <div key={idx} className="grid grid-cols-1 sm:grid-cols-12 gap-3 text-sm">
              <div className="sm:col-span-3 text-xs font-semibold text-[#002E58]/80">
                {[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}
              </div>
              <div className="sm:col-span-9 border-l border-slate-200 sm:pl-4">
                <p className="font-bold text-slate-950">{ed.institution}</p>
                <p className="text-xs sm:text-sm text-[#343434]">{[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}</p>
              </div>
            </div>
          ))}
        </section>
      )}

      {skills.length > 0 && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-bold uppercase tracking-widest text-[#002E58]">Skills</h2>
          <div className="sm:col-span-9 grid grid-cols-2 sm:grid-cols-3 gap-x-4 gap-y-1.5 text-xs sm:text-sm border-l border-slate-200 sm:pl-4">
            {skills.map((s, idx) => (
              <span key={idx} className="flex items-center gap-1.5">
                <span className="h-1.5 w-1.5 rounded-full bg-[#002E58]" />
                {s}
              </span>
            ))}
          </div>
        </section>
      )}

      {(certifications.length > 0 || projects.length > 0 || languages.length > 0) && (
        <section className="grid grid-cols-1 sm:grid-cols-12 gap-3 border-t border-slate-200 pt-5">
          <h2 className="sm:col-span-3 text-xs font-bold uppercase tracking-widest text-[#002E58]">Additional</h2>
          <div className="sm:col-span-9 space-y-2.5 text-xs sm:text-sm border-l border-slate-200 sm:pl-4">
            {certifications.map((c, idx) => (
              <p key={idx}>
                <strong className="text-slate-900">{c.name}</strong> {c.issuer ? `— ${c.issuer}` : ''} {c.year ? `(${c.year})` : ''}
              </p>
            ))}
            {projects.map((p, idx) => (
              <p key={idx}>
                <strong className="text-slate-900">{p.name}:</strong> {p.description}
              </p>
            ))}
            {languages.length > 0 && (
              <p><strong className="text-slate-900">Languages:</strong> {languages.join(', ')}</p>
            )}
          </div>
        </section>
      )}
    </article>
  );
}

/** Template 10 — Georgia Serif (inspired by CV 19: Georgia serif typography + #252932 ink + #CCCCCC dividers) */
function GeorgiaSerifTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article
      className="cv-print-sheet bg-white text-[#252932] rounded-xl border border-slate-200 shadow-md p-6 sm:p-11 space-y-6"
      style={{ fontFamily: 'Georgia, Cambria, "Times New Roman", serif' }}
    >
      <header className="flex flex-col sm:flex-row sm:items-center justify-between gap-5 border-b border-[#CCCCCC] pb-5">
        <div className="min-w-0 flex-1 space-y-1">
          <h1 className="text-3xl sm:text-4xl font-bold tracking-tight text-[#252932]">{cv.fullName || 'Your Name'}</h1>
          {cv.headline && <p className="text-sm sm:text-base italic text-slate-600">{cv.headline}</p>}
          <div className="pt-2 font-sans">
            <ContactRow cv={cv} />
          </div>
        </div>
        <CvAvatar
          photoUrl={cv.photoUrl}
          fullName={cv.fullName}
          className="h-20 w-20 sm:h-24 sm:w-24 rounded-md border border-[#CCCCCC]"
          fallbackClass="bg-[#252932] text-white"
          onEditPhoto={onEditPhoto}
        />
      </header>

      {cv.summary && (
        <section>
          <h2 className="text-sm font-bold uppercase tracking-widest text-[#252932] border-b border-[#CCCCCC] pb-1 mb-2.5">
            Profile
          </h2>
          <p className="text-sm leading-relaxed text-[#252932]/90">{cv.summary}</p>
        </section>
      )}

      {experiences.length > 0 && (
        <section className="space-y-4">
          <h2 className="text-sm font-bold uppercase tracking-widest text-[#252932] border-b border-[#CCCCCC] pb-1">
            Professional Experience
          </h2>
          {experiences.map((exp, idx) => (
            <div key={idx} className="space-y-1">
              <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                <h3 className="text-base font-bold text-[#252932]">{exp.role}</h3>
                <span className="text-xs italic text-slate-500">
                  {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                </span>
              </div>
              <p className="text-xs sm:text-sm italic text-slate-600">
                {exp.company}{exp.location ? `, ${exp.location}` : ''}
              </p>
              {exp.highlights.length > 0 && (
                <ul className="list-disc pl-5 space-y-1 text-sm text-[#252932]/90 pt-1">
                  {exp.highlights.map((h, i) => (
                    <li key={i} className="leading-relaxed">{h}</li>
                  ))}
                </ul>
              )}
            </div>
          ))}
        </section>
      )}

      {skills.length > 0 && (
        <section>
          <h2 className="text-sm font-bold uppercase tracking-widest text-[#252932] border-b border-[#CCCCCC] pb-1 mb-2.5">
            Areas of Expertise
          </h2>
          <div className="grid grid-cols-2 sm:grid-cols-3 gap-x-6 gap-y-1 text-sm">
            {skills.map((s, idx) => (
              <p key={idx}>• {s}</p>
            ))}
          </div>
        </section>
      )}

      {educations.length > 0 && (
        <section className="space-y-2.5">
          <h2 className="text-sm font-bold uppercase tracking-widest text-[#252932] border-b border-[#CCCCCC] pb-1">
            Education
          </h2>
          {educations.map((ed, idx) => (
            <div key={idx} className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5 text-sm">
              <div>
                <span className="font-bold">{ed.institution}</span>
                {(ed.degree || ed.fieldOfStudy) && (
                  <span> — {[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}</span>
                )}
              </div>
              <span className="text-xs italic text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</span>
            </div>
          ))}
        </section>
      )}

      {(projects.length > 0 || certifications.length > 0 || languages.length > 0) && (
        <section className="space-y-2">
          <h2 className="text-sm font-bold uppercase tracking-widest text-[#252932] border-b border-[#CCCCCC] pb-1">
            Credentials &amp; Projects
          </h2>
          {certifications.map((c, idx) => (
            <p key={idx} className="text-sm">
              <strong>{c.name}</strong>{c.issuer ? `, ${c.issuer}` : ''}{c.year ? ` (${c.year})` : ''}
            </p>
          ))}
          {projects.map((p, idx) => (
            <p key={idx} className="text-sm">
              <strong>{p.name}:</strong> {p.description}
            </p>
          ))}
          {languages.length > 0 && (
            <p className="text-sm"><strong>Languages:</strong> {languages.join(', ')}</p>
          )}
        </section>
      )}
    </article>
  );
}

/** Template 11 — Corporate Blue Split (inspired by CV 13 & 14: 50/50 top header + #003D73 corporate blue accents) */
function CorporateBlueTemplate({ cv, onEditPhoto }: { cv: RenderableCv; onEditPhoto?: () => void }) {
  const { experiences, educations, skills, projects, certifications, languages } = cv.profileData;
  return (
    <article className="cv-print-sheet bg-white text-[#343434] rounded-xl border border-slate-200 shadow-md overflow-hidden">
      <div className="h-2 bg-[#003D73]" />
      <div className="p-6 sm:p-10 space-y-6">
        <header className="grid grid-cols-1 sm:grid-cols-12 gap-5 items-center border-b border-slate-200 pb-6">
          <div className="sm:col-span-7 flex items-center gap-4">
            <CvAvatar
              photoUrl={cv.photoUrl}
              fullName={cv.fullName}
              className="h-20 w-20 rounded-xl border-2 border-[#003D73]/25"
              fallbackClass="bg-[#003D73] text-white"
              onEditPhoto={onEditPhoto}
            />
            <div className="min-w-0">
              <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-[#003D73]">{cv.fullName || 'Your Name'}</h1>
              {cv.headline && <p className="text-xs sm:text-sm font-medium text-slate-600 mt-1">{cv.headline}</p>}
            </div>
          </div>
          <div className="sm:col-span-5 text-xs space-y-1.5 sm:border-l sm:border-slate-200 sm:pl-5 text-slate-600">
            {cv.email && <p className="flex items-center gap-2 break-all"><Mail className="h-3.5 w-3.5 text-[#003D73] shrink-0" />{cv.email}</p>}
            {cv.phone && <p className="flex items-center gap-2"><Phone className="h-3.5 w-3.5 text-[#003D73] shrink-0" />{cv.phone}</p>}
            {cv.location && <p className="flex items-center gap-2"><MapPin className="h-3.5 w-3.5 text-[#003D73] shrink-0" />{cv.location}</p>}
            {cv.linkedInUrl && <p className="flex items-center gap-2 break-all"><Linkedin className="h-3.5 w-3.5 text-[#003D73] shrink-0" />{cv.linkedInUrl.replace(/^https?:\/\/(www\.)?/i, '')}</p>}
            {cv.websiteUrl && <p className="flex items-center gap-2 break-all"><Globe className="h-3.5 w-3.5 text-[#003D73] shrink-0" />{cv.websiteUrl.replace(/^https?:\/\//i, '')}</p>}
          </div>
        </header>

        {cv.summary && (
          <section className="rounded-lg bg-slate-50 border-l-4 border-[#003D73] p-4">
            <p className="text-sm leading-relaxed text-[#343434]">{cv.summary}</p>
          </section>
        )}

        {experiences.length > 0 && (
          <section className="space-y-4">
            <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
              Experience
            </h2>
            {experiences.map((exp, idx) => (
              <div key={idx} className="space-y-1">
                <div className="flex flex-col sm:flex-row sm:items-baseline sm:justify-between gap-0.5">
                  <h3 className="text-sm font-bold text-slate-950">
                    {exp.role} <span className="text-[#003D73] font-semibold">| {exp.company}</span>
                  </h3>
                  <span className="text-xs font-semibold text-slate-500">
                    {[exp.startDate, exp.isCurrent ? 'Present' : exp.endDate].filter(Boolean).join(' – ')}
                  </span>
                </div>
                {exp.location && <p className="text-xs text-slate-500">{exp.location}</p>}
                {exp.highlights.length > 0 && (
                  <ul className="list-disc pl-5 space-y-1 text-xs sm:text-sm text-[#343434] pt-1">
                    {exp.highlights.map((h, i) => (
                      <li key={i}>{h}</li>
                    ))}
                  </ul>
                )}
              </div>
            ))}
          </section>
        )}

        <div className="grid grid-cols-1 sm:grid-cols-12 gap-6">
          <div className="sm:col-span-7 space-y-5">
            {educations.length > 0 && (
              <section className="space-y-2.5">
                <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
                  Education
                </h2>
                {educations.map((ed, idx) => (
                  <div key={idx} className="text-sm">
                    <p className="font-bold text-slate-950">{ed.institution}</p>
                    <p className="text-xs sm:text-sm text-[#343434]">
                      {[ed.degree, ed.fieldOfStudy].filter(Boolean).join(', ')}
                    </p>
                    {(ed.startYear || ed.endYear) && (
                      <p className="text-xs text-slate-500">{[ed.startYear, ed.endYear].filter(Boolean).join(' – ')}</p>
                    )}
                  </div>
                ))}
              </section>
            )}

            {projects.length > 0 && (
              <section className="space-y-2">
                <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
                  Projects
                </h2>
                {projects.map((p, idx) => (
                  <div key={idx} className="text-xs sm:text-sm">
                    <span className="font-bold text-slate-950">{p.name}:</span> {p.description}
                  </div>
                ))}
              </section>
            )}
          </div>

          <div className="sm:col-span-5 space-y-5">
            {skills.length > 0 && (
              <section className="space-y-2">
                <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
                  Key Skills
                </h2>
                <div className="flex flex-wrap gap-1.5">
                  {skills.map((s, idx) => (
                    <span key={idx} className="rounded bg-[#003D73]/10 px-2.5 py-1 text-xs font-semibold text-[#003D73]">
                      {s}
                    </span>
                  ))}
                </div>
              </section>
            )}

            {certifications.length > 0 && (
              <section className="space-y-1.5">
                <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
                  Certifications
                </h2>
                {certifications.map((c, idx) => (
                  <p key={idx} className="text-xs text-[#343434]">
                    <strong className="text-slate-900">{c.name}</strong> {c.year ? `(${c.year})` : ''}
                  </p>
                ))}
              </section>
            )}

            {languages.length > 0 && (
              <section className="space-y-1">
                <h2 className="text-xs font-bold uppercase tracking-widest text-[#003D73] border-b-2 border-[#003D73]/20 pb-1">
                  Languages
                </h2>
                <p className="text-xs text-[#343434]">{languages.join(' · ')}</p>
              </section>
            )}
          </div>
        </div>
      </div>
    </article>
  );
}

export function CvTemplateRenderer({
  cv,
  onEditPhoto,
}: {
  cv: RenderableCv;
  onEditPhoto?: () => void;
}) {
  switch (cv.templateKey) {
    case 'modern-split':
      return <ModernSplitTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'navy-cascade':
      return <NavyCascadeTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'navy-mirror':
      return <NavyMirrorTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'charcoal-mist':
      return <CharcoalMistTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'timeline-pro':
      return <TimelineProTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'chrono-navy':
      return <ChronoNavyTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'georgia-serif':
      return <GeorgiaSerifTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'corporate-blue':
      return <CorporateBlueTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'minimal-editorial':
      return <MinimalEditorialTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'tech-grid':
      return <TechGridTemplate cv={cv} onEditPhoto={onEditPhoto} />;
    case 'executive-classic':
    default:
      return <ExecutiveClassicTemplate cv={cv} onEditPhoto={onEditPhoto} />;
  }
}
