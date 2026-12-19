import type {
  AdminAiSettings,
  AdminAnalytics,
  AuthResponse,
  AutoFixCvResponse,
  CvListItemResponse,
  CvTemplate,
  LinkedInImportPreviewResponse,
  OwnerCvDetailResponse,
  PrivateEvaluationResponse,
  PublicCvResponse,
  PublicThemeSettings,
  UpsertCvRequest,
  UserProfile,
} from '../types/cv';

const TOKEN_STORAGE_KEY = 'innercv_token';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_STORAGE_KEY);
}

export function setStoredToken(token: string | null): void {
  if (token) localStorage.setItem(TOKEN_STORAGE_KEY, token);
  else localStorage.removeItem(TOKEN_STORAGE_KEY);
}

export class ApiError extends Error {
  status: number;
  errors?: Record<string, string[]>;

  constructor(message: string, status: number, errors?: Record<string, string[]>) {
    super(message);
    this.status = status;
    this.errors = errors;
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(init.headers);
  if (!headers.has('Content-Type') && init.body) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const res = await fetch(path, { ...init, headers });

  if (!res.ok) {
    let message = `Request failed (${res.status})`;
    let errors: Record<string, string[]> | undefined;
    try {
      const problem = await res.json();
      message = problem.detail || problem.title || message;
      errors = problem.errors;
    } catch {
      // non-JSON error body
    }
    throw new ApiError(message, res.status, errors);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  return (await res.json()) as T;
}

export const api = {
  // Auth
  register: (body: { fullName: string; email: string; password: string }) =>
    request<AuthResponse>('/api/v1/auth/register', { method: 'POST', body: JSON.stringify(body) }),
  login: (body: { email: string; password: string }) =>
    request<AuthResponse>('/api/v1/auth/login', { method: 'POST', body: JSON.stringify(body) }),
  me: () => request<UserProfile>('/api/v1/auth/me'),
  updateMyTheme: (preferredTheme: string | null) =>
    request<UserProfile>('/api/v1/auth/me/theme', {
      method: 'PUT',
      body: JSON.stringify({ preferredTheme }),
    }),

  // Settings & Templates
  getThemeSettings: () => request<PublicThemeSettings>('/api/v1/settings/theme'),
  getTemplates: () => request<CvTemplate[]>('/api/v1/settings/templates'),

  // CVs & LinkedIn Import
  importLinkedIn: (body: {
    linkedInUrl: string;
    rawProfileText?: string;
    linkedInPhotoUrl?: string;
    templateKey?: string;
    saveToAccount?: boolean;
  }) =>
    request<LinkedInImportPreviewResponse>('/api/v1/cvs/import-linkedin', {
      method: 'POST',
      body: JSON.stringify(body),
    }),
  importLinkedInPdf: async (file: File, linkedInUrl?: string, templateKey?: string) => {
    const form = new FormData();
    form.append('file', file);
    if (linkedInUrl?.trim()) form.append('linkedInUrl', linkedInUrl.trim());
    if (templateKey?.trim()) form.append('templateKey', templateKey.trim());

    const token = getStoredToken();
    const headers = new Headers();
    if (token) headers.set('Authorization', `Bearer ${token}`);

    const res = await fetch('/api/v1/cvs/import-linkedin-pdf', {
      method: 'POST',
      headers,
      body: form,
    });

    if (!res.ok) {
      let message = `PDF import failed (${res.status})`;
      try {
        const problem = await res.json();
        message = problem.detail || problem.title || message;
      } catch {
        // non-JSON
      }
      throw new ApiError(message, res.status);
    }

    return (await res.json()) as LinkedInImportPreviewResponse;
  },
  evaluateDraft: (body: UpsertCvRequest) =>
    request<PrivateEvaluationResponse>('/api/v1/cvs/evaluate-draft', {
      method: 'POST',
      body: JSON.stringify(body),
    }),
  autoFixDraft: (draft: UpsertCvRequest, fixCode?: string) =>
    request<AutoFixCvResponse>('/api/v1/cvs/auto-fix', {
      method: 'POST',
      body: JSON.stringify({ draft, fixCode }),
    }),
  getMyCvs: () => request<CvListItemResponse[]>('/api/v1/cvs'),
  getCvById: (id: string) => request<OwnerCvDetailResponse>(`/api/v1/cvs/${id}`),
  createCv: (body: UpsertCvRequest) =>
    request<OwnerCvDetailResponse>('/api/v1/cvs', { method: 'POST', body: JSON.stringify(body) }),
  updateCv: (id: string, body: UpsertCvRequest) =>
    request<OwnerCvDetailResponse>(`/api/v1/cvs/${id}`, { method: 'PUT', body: JSON.stringify(body) }),
  updateCvPhoto: (id: string, photoUrl: string | null) =>
    request<{ photoUrl: string | null }>(`/api/v1/cvs/${id}/photo`, {
      method: 'PUT',
      body: JSON.stringify({ photoUrl }),
    }),
  deleteCv: (id: string) => request<void>(`/api/v1/cvs/${id}`, { method: 'DELETE' }),
  reEvaluateCv: (id: string) =>
    request<PrivateEvaluationResponse>(`/api/v1/cvs/${id}/evaluate`, { method: 'POST' }),

  // Public CV (no ratings!)
  getPublicCv: (slug: string) => request<PublicCvResponse>(`/api/v1/public/cvs/${encodeURIComponent(slug)}`),

  // Admin
  adminUpdateTheme: (body: { activeTheme: string; allowUserThemeOverride: boolean; siteName?: string }) =>
    request<PublicThemeSettings>('/api/v1/admin/settings/theme', {
      method: 'PUT',
      body: JSON.stringify(body),
    }),
  adminGetAiSettings: () => request<AdminAiSettings>('/api/v1/admin/settings/ai'),
  adminUpdateAiSettings: (body: {
    geminiAiEnabled: boolean;
    geminiApiKey?: string;
    clearApiKey?: boolean;
    geminiModel?: string;
  }) =>
    request<AdminAiSettings>('/api/v1/admin/settings/ai', {
      method: 'PUT',
      body: JSON.stringify(body),
    }),
  adminGetTemplates: () => request<CvTemplate[]>('/api/v1/admin/templates'),
  adminUpdateTemplate: (id: string, body: { isEnabled: boolean; isDefault: boolean }) =>
    request<CvTemplate>(`/api/v1/admin/templates/${id}`, {
      method: 'PUT',
      body: JSON.stringify(body),
    }),
  adminGetAnalytics: () => request<AdminAnalytics>('/api/v1/admin/analytics'),
};
