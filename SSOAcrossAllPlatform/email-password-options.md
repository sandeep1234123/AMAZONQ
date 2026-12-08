# Email Password Options for Keycloak SMTP

## Option 1: Gmail App Password (Recommended)
**Required for Gmail accounts with 2FA enabled**

### Steps:
1. Go to: https://myaccount.google.com/security
2. Enable **2-Step Verification** (if not enabled)
3. Go to **App passwords**
4. Select app: **Mail**
5. Generate 16-character password
6. Use this password in Keycloak SMTP settings

### Keycloak Configuration:
```
Username: sandeepkumar1464@gmail.com
Password: [16-character app password like: abcd efgh ijkl mnop]
```

## Option 2: Regular Gmail Password
**Only works if 2FA is disabled**

### Requirements:
- Gmail account without 2-Step Verification
- Less secure app access enabled (deprecated by Google)

### Not Recommended:
- Google has deprecated this method
- Security risk

## Option 3: Skip Email Configuration (For Testing)
**Use console output instead of real emails**

### Current Magic Link App Setup:
- Already logs Magic Link to console
- No email configuration needed
- Perfect for development/testing

### Test Flow:
1. Enter email in Magic Link app
2. Check console output for Magic Link URL
3. Copy and paste URL in browser
4. Authenticate successfully

## Recommendation for Testing:
**Use Option 3** - Skip email setup and use console output for Magic Link URLs.

**For Production**: Use Option 1 with Gmail App Password or professional email service like SendGrid.