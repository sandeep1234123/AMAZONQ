# Magic Link Authentication Setup with Keycloak

## Overview
Passwordless authentication using Magic Links through Keycloak for secure, email-based login.

## Keycloak Configuration Steps

### Step 1: Configure Email Settings in Keycloak
1. Go to: `http://localhost:8080/admin`
2. Login: admin/admin
3. Select: `sso-realm`
4. Left menu → **Realm Settings** → **Email** tab
5. Configure SMTP:
```
Host: smtp.gmail.com
Port: 587
From: sandeepkumar1464@gmail.com
From Display Name: Magic Link App
Enable StartTLS: ON
Enable Authentication: ON
Username: sandeepkumar1464@gmail.com
Password: [Gmail App Password - 16 characters]
```

**Note**: Use Gmail App Password, not regular password
6. Click **Save** and **Test connection**
7. Send test email to verify configuration

### Step 2: Enable Magic Link Authentication Flow
1. **Authentication** → **Flows**
2. Copy **Browser** flow → Name: `Magic Link Flow`
3. **Actions** → **Add execution**
4. Select: `Magic Link Authenticator`
5. Set **Requirement**: `REQUIRED`

### Step 3: Create Magic Link Client
1. **Clients** → **Create client**
2. Configure:
```
Client ID: magic-link-app
Client Type: OpenID Connect
Client Authentication: ON
Valid Redirect URIs: http://localhost:5200/*
Web Origins: http://localhost:5200
```
3. **Authentication Flow Overrides**:
   - Browser Flow: `Magic Link Flow`

### Step 4: Configure Magic Link Settings
1. **Authentication** → **Required Actions**
2. Enable: `Send Magic Link`
3. Set as **Default Action**: ON

## Application Structure

### Step 5: Create MagicLinkApp Project
```bash
dotnet new mvc -n MagicLinkApp
cd MagicLinkApp
dotnet add package Microsoft.AspNetCore.Authentication.OpenIdConnect
dotnet add package MailKit
```

### Step 6: Configure appsettings.json
```json
{
  "Keycloak": {
    "Authority": "http://localhost:8080/realms/sso-realm",
    "ClientId": "magic-link-app",
    "ClientSecret": "magic-link-secret",
    "RequireHttpsMetadata": false,
    "ResponseType": "code",
    "Scope": "openid profile email",
    "SaveTokens": true
  },
  "Email": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password"
  }
}
```

## Magic Link Flow Implementation

### Step 7: Magic Link Generation Process
```
User enters email → App generates token → Keycloak validates → Email sent → User clicks → Authentication
```

### Step 8: Token Structure
```json
{
  "email": "user@example.com",
  "token": "unique-secure-token",
  "expiry": "timestamp",
  "client_id": "magic-link-app",
  "redirect_uri": "http://localhost:5200/auth/callback"
}
```

### Step 9: Security Features
- **Time-sensitive**: 15-minute expiration
- **Single-use**: Token invalidated after use
- **Secure generation**: Cryptographically secure random tokens
- **Email verification**: Only sent to registered emails
- **Rate limiting**: Prevent spam requests

## Testing Magic Link

### Step 10: Test User Setup
1. Create user in Keycloak:
```
Username: magicuser
Email: sandeepkumar1464@gmail.com
Email verified: ON
Enabled: ON
```
2. No password required for Magic Link users

### Step 11: Test Flow
1. Access: `http://localhost:5200`
2. Click "Login with Magic Link"
3. Enter: `sandeepkumar1464@gmail.com`
4. Check email for Magic Link
5. Click link → Auto-login to application

## Integration with Existing SSO

### Step 12: Cross-App Magic Link Access
- Magic Link authentication creates SSO session
- User can access App1, App2, App3 without re-authentication
- Same role-based access control applies
- Logout works across all applications

## Security Considerations
- ✅ HTTPS required in production
- ✅ Email verification mandatory
- ✅ Token expiration enforced
- ✅ Rate limiting implemented
- ✅ Audit logging enabled