# Fix Keycloak Email Configuration

## Problem: "Failed to send email" error
**Cause**: Incorrect SMTP configuration in Keycloak

## Solution: Configure Gmail SMTP

### Step 1: Generate Gmail App Password
1. Go to: https://myaccount.google.com/security
2. Enable **2-Step Verification**
3. Go to **App passwords**
4. Generate password for "Mail"
5. Copy the 16-character app password

### Step 2: Configure Keycloak Email Settings
1. Go to: `http://localhost:8080/admin`
2. Login: admin/admin
3. Select: `sso-realm`
4. Left menu → **Realm Settings** → **Email** tab

### Step 3: SMTP Configuration
```
Host: smtp.gmail.com
Port: 587
From Display Name: Magic Link App
From: sandeepkumar1464@gmail.com
Reply To: sandeepkumar1464@gmail.com
Reply To Display Name: Magic Link Support
Envelope From: sandeepkumar1464@gmail.com
Enable StartTLS: ON
Enable Authentication: ON
Username: sandeepkumar1464@gmail.com
Password: [16-character app password from Step 1]
```

### Step 4: Test Email
1. Click **Test connection**
2. Should show "Success"
3. Enter test email: `sandeepkumar1464@gmail.com`
4. Click **Send test email**
5. Check inbox for test email

## Alternative: Use Console Output (Development)

### For Testing Without Email Setup:
The Magic Link app already logs the link to console:

```
=== MAGIC LINK FOR sandeepkumar1464@gmail.com ===
http://localhost:5200/Home/VerifyMagicLink?token=...
=== COPY AND PASTE IN BROWSER ===
```

### Steps:
1. Enter email in Magic Link app
2. Check console/terminal output
3. Copy the Magic Link URL
4. Paste in browser to authenticate

## Production Email Services:
- **SendGrid**: Professional email service
- **AWS SES**: Amazon email service  
- **Mailgun**: Developer-friendly email API
- **SMTP**: Any SMTP provider