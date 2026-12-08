# Fix Gmail SMTP Error in Keycloak

## Problem: "Failed to send email" with regular Gmail password
**Cause**: Gmail blocks regular passwords for SMTP authentication

## Solution 1: Use Gmail App Password

### Step 1: Generate App Password
1. Go to: https://myaccount.google.com/security
2. Enable **2-Step Verification**
3. Go to **App passwords**
4. Generate password for "Mail"
5. Copy 16-character password (format: abcd efgh ijkl mnop)

### Step 2: Update Keycloak Settings
```
Host: smtp.gmail.com
Port: 587
Enable SSL: OFF
Enable StartTLS: ON
Authentication: Enabled
Username: sandeepkumar1464@gmail.com
Password: [16-character app password from Step 1]
```

**Important**: Use StartTLS, not SSL for port 587

## Solution 2: Skip Email (Recommended for Testing)

### Use Console Output Instead
1. **Don't configure email in Keycloak**
2. **Magic Link app logs URLs to console**
3. **Copy Magic Link from console output**
4. **Paste in browser to authenticate**

### Test Flow:
1. Run Magic Link app: `dotnet run --urls="http://localhost:5200"`
2. Enter email: `sandeepkumar1464@gmail.com`
3. Check console output:
```
=== MAGIC LINK FOR sandeepkumar1464@gmail.com ===
http://localhost:5200/Home/VerifyMagicLink?token=...
=== COPY AND PASTE IN BROWSER ===
```
4. Copy URL and paste in browser
5. Authenticate successfully

## Why Regular Password Fails:
- Gmail requires App Password for SMTP
- Regular password blocked for security
- 2FA must be enabled for App Password

## Recommendation:
**Use Solution 2** for testing - no email setup needed, Magic Link works via console output.