export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  fullName: string;
  email: string;
  password: string;
  role: 'User' | 'Admin';
}

export interface AuthUser {
  id: number;
  fullName: string;
  email: string;
  role: 'User' | 'Admin';
  sessionExpiresAtUtc: string;
  sessionFingerprint: string;
  sessionRegenerated: boolean;
}

export interface ProtectedDashboardResponse {
  message: string;
  authenticatedAs: string;
  role: string;
  serverTimeUtc: string;
  sessionExpiresAtUtc: string;
  activeSessionsCount: number;
}
