export interface CvExperienceItem {
  company: string;
  role: string;
  location: string;
  startDate: string;
  endDate: string;
  isCurrent: boolean;
  highlights: string[];
}

export interface CvEducationItem {
  institution: string;
  degree: string;
  fieldOfStudy: string;
  startYear: string;
  endYear: string;
}

export interface CvProjectItem {
  name: string;
  description: string;
  url: string;
  technologies: string[];
}

export interface CvCertificationItem {
  name: string;
  issuer: string;
  year: string;
}

export interface CvProfileData {
  experiences: CvExperienceItem[];
  educations: CvEducationItem[];
  skills: string[];
  projects: CvProjectItem[];
  certifications: CvCertificationItem[];
  languages: string[];
}

export interface UpsertCvRequest {
  title: string;
  templateKey: string;
  isPublic: boolean;
  linkedInUrl?: string | null;
  fullName: string;
  headline: string;
  email: string;
  phone: string;
  location: string;
  websiteUrl: string;
  photoUrl?: string | null;
  summary: string;
  profileData: CvProfileData;
}

export interface CvCategoryScore {
  category: string;
  score: number;
  maxScore: number;
  summary: string;
}

export interface CvFeedbackPoint {
  category: string;
  title: string;
  detail: string;
  severity: 'High' | 'Medium' | 'Low' | string;
  fixCode?: string | null;
  canAutoFix?: boolean;
}

export interface CvImprovementSuggestion {
  category: string;
  priority: 'High' | 'Medium' | 'Low' | string;
  actionTitle: string;
  recommendation: string;
  exampleRewrite?: string | null;
  estimatedScoreGain: number;
  fixCode?: string | null;
  canAutoFix?: boolean;
}

export interface CvFieldDiff {
  section: string;
  before: string;
  after: string;
}

export interface AutoFixCvResponse {
  updatedDraft: UpsertCvRequest;
  updatedEvaluation: PrivateEvaluationResponse;
  appliedChanges: string[];
  diffs: CvFieldDiff[];
  scoreBefore: number;
  scoreAfter: number;
  engineUsed: string;
}

export interface PrivateEvaluationResponse {
  overallScore: number;
  grade: string;
  atsReadinessScore: number;
  impactScore: number;
  completenessScore: number;
  clarityScore: number;
  categoryScores: CvCategoryScore[];
  strongPoints: CvFeedbackPoint[];
  weakPoints: CvFeedbackPoint[];
  improvements: CvImprovementSuggestion[];
  evaluatedAtUtc: string;
  isPrivateOnly: boolean;
}

export interface OwnerCvDetailResponse {
  id: string;
  publicSlug: string;
  title: string;
  templateKey: string;
  isPublic: boolean;
  linkedInUrl?: string | null;
  fullName: string;
  headline: string;
  email: string;
  phone: string;
  location: string;
  websiteUrl: string;
  photoUrl?: string | null;
  summary: string;
  profileData: CvProfileData;
  createdAtUtc: string;
  updatedAtUtc: string;
  privateEvaluation: PrivateEvaluationResponse;
}

export interface PublicCvResponse {
  publicSlug: string;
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
  updatedAtUtc: string;
}

export interface CvListItemResponse {
  id: string;
  publicSlug: string;
  title: string;
  fullName: string;
  headline: string;
  templateKey: string;
  isPublic: boolean;
  privateOverallScore?: number | null;
  privateGrade?: string | null;
  updatedAtUtc: string;
}

export interface LinkedInImportPreviewResponse {
  sourceMode: string;
  importNote?: string | null;
  savedCvId?: string | null;
  publicSlug?: string | null;
  draftCv: UpsertCvRequest;
  privateEvaluation: PrivateEvaluationResponse;
}

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  role: 'User' | 'Admin' | string;
  preferredTheme?: string | null;
}

export interface AuthResponse {
  token: string;
  user: UserProfile;
}

export interface PublicThemeSettings {
  activeTheme: string;
  allowUserThemeOverride: boolean;
  siteName: string;
  updatedAtUtc?: string | null;
  geminiAiActive?: boolean;
}

export interface AdminAiSettings {
  geminiAiEnabled: boolean;
  hasGeminiApiKey: boolean;
  geminiModel: string;
  updatedAtUtc?: string | null;
}

export interface CvTemplate {
  id: string;
  key: string;
  name: string;
  description: string;
  accentColor: string;
  isEnabled: boolean;
  isDefault: boolean;
  sortOrder: number;
}

export interface AdminAnalytics {
  totalUsers: number;
  totalCvs: number;
  publicCvs: number;
  averagePrivateScore: number;
  templateUsage: { templateKey: string; count: number }[];
}
