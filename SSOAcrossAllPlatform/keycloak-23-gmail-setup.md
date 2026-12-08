# Keycloak 23.04 Gmail SMTP Setup - Detailed Steps

## Why Gmail Password Fails:
- **Gmail blocks regular passwords for SMTP since 2022**
- **Must use App Password (16-character code)**
- **2-Step Verification required**

## Step-by-Step Gmail App Password Setup

### Step 1: Enable 2-Step Verification
1. Go to: https://myaccount.google.com/security
2. Sign in with: sandeepkumar1464@gmail.com
3. Find **2-Step Verification** section
4. Click **Get started** or **Turn on**
5. Follow prompts to enable 2FA (phone verification)

### Step 2: Generate App Password
1. After 2FA is enabled, go back to: https://myaccount.google.com/security
2. Find **App passwords** section
3. Click **App passwords**
4. Select app: **Mail**
5. Select device: **Other (Custom name)**
6. Enter name: **Keycloak SMTP**
7. Click **Generate**
8. **Copy the 16-character password** (format: abcd efgh ijkl mnop)

### Step 3: Configure Keycloak 23.04 Email Settings
1. Go to: `http://localhost:8080/admin`
2. Login: admin/admin
3. Select realm: **sso-realm**
4. Left sidebar → **Realm settings**
5. Click **Email** tab

### Step 4: Exact Keycloak Configuration
```
Host: smtp.gmail.com
Port: 587
From Display Name: Magic Link App
From: sandeepkumar1464@gmail.com
Reply To: sandeepkumar1464@gmail.com
Reply To Display Name: Magic Link Support
Envelope From: sandeepkumar1464@gmail.com

Encryption:
☐ Enable SSL (UNCHECK this)
☑ Enable StartTLS (CHECK this)

Authentication:
☑ Enabled (CHECK this)
Username: sandeepkumar1464@gmail.com
Password: [paste 16-character app password here]
```

### Step 5: Test Configuration
1. Click **Save**
2. Click **Test connection** → Should show "Success"
3. Enter email: sandeepkumar1464@gmail.com
4. Click **Send test email**
5. Check Gmail inbox for test email

## Alternative: Skip Email Configuration

### If App Password Setup Fails:
**Use Magic Link without email (console output)**

1. **Don't configure email in Keycloak**
2. **Run Magic Link app**
3. **Magic Link appears in console**
4. **Copy and paste URL to authenticate**

### Console Output Example:
```
=== MAGIC LINK FOR sandeepkumar1464@gmail.com ===
http://localhost:5200/Home/VerifyMagicLink?token=eyJ...
=== COPY AND PASTE IN BROWSER ===
```

## Common Keycloak 23.04 Issues:

### Issue 1: SSL vs StartTLS
- **Port 587**: Use StartTLS (not SSL)
- **Port 465**: Use SSL (not StartTLS)

### Issue 2: Authentication Required
- Must check "Authentication Enabled"
- Must use App Password (not regular password)

### Issue 3: From Email Format
- Must match Gmail account exactly
- Use full email address: sandeepkumar1464@gmail.com

## Recommendation:
**For testing Magic Link functionality, skip email setup and use console output method.**