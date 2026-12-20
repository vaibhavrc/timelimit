export const environment = {
  production: false,
  apiBaseUrl: 'https://localhost:7002',
  auth: {
    issuer: 'https://localhost:7002/',
    clientId: 'timelimit-angular',
    redirectUri: 'http://localhost:4200/auth/callback',
    postLogoutRedirectUri: 'http://localhost:4200',
    scope: 'openid profile email offline_access api',
  },
};
