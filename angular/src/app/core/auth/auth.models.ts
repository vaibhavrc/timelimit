export interface CurrentUserDto {
  id: string;
  userName: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface AuthResponseDto {
  accessToken: string;
  tokenType: string;
  expiresAtUtc: string;
  refreshToken: string | null;
  refreshTokenExpiresAtUtc: string | null;
  rememberMe: boolean;
  user: CurrentUserDto;
}

export interface RegisterRequestDto {
  userName: string;
  email: string;
  fullName: string;
  password: string;
  confirmPassword: string;
  rememberMe: boolean;
}

export interface LoginRequestDto {
  userNameOrEmail: string;
  password: string;
  rememberMe: boolean;
}

export interface RefreshTokenRequestDto {
  refreshToken: string;
}

export interface LogoutRequestDto {
  refreshToken: string | null;
}

export interface ApiErrorDto {
  code: string;
  message: string;
  traceId?: string;
  validationErrors?: Record<string, string[]>;
}
