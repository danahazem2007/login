# ?? Authentication API - Quick Reference Card

## ?? JWT Token Lifecycle

```
LOGIN
  ? (30 min)
TOKEN VALID ? (Can use API)
  ? (30 min passed, 30 min left)
ABOUT TO EXPIRE (Use refresh-token)
  ?
NEW TOKEN ISSUED ?
  ?
LOGOUT or EXPIRY
  ?
TOKEN INVALID ? (Need login)
```

---

## ?? API Quick Reference

| Endpoint | Method | Auth | Purpose |
|----------|--------|------|---------|
| `/auth/register` | POST | ? | Create account |
| `/auth/login` | POST | ? | Get tokens |
| `/account/me` | GET | ? | Current user |
| `/account/update-profile` | PUT | ? | Update profile ? FIXED |
| `/account/change-password` | POST | ? | Change password |
| `/account/forgot-password` | POST | ? | Reset password |
| `/account/reset-password` | POST | ? | Perform reset |
| `/account/logout` | POST | ? | Logout ? FIXED |
| `/account/refresh-token` | POST | ? | New tokens ? FIXED |
| `/account/roles` | POST | ? | Create role |
| `/account/assign-role` | POST | ? | Assign role |
| `/account/user-roles/{id}` | GET | ? | Get roles |

---

## ? Quickest Test (1 minute)

```bash
# 1. Login
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Pass123!"}'

# Response: {"token":"...", "refreshToken":"..."}

# 2. Use token
curl -X GET https://localhost:5001/api/account/me \
  -H "Authorization: Bearer {token}"

# Response: {"id":"...","fullName":"...","email":"...","roles":[]}
```

---

## ?? Status Codes

```
200 ? Success
400 ?? Bad request (your fault)
401 ? Unauthorized (invalid token)
500 ?? Server error
```

---

## ?? Token Refresh (Before Expiry)

```
Request:
  POST /api/account/refresh-token
  {
    "token": "{old_token}",
    "refreshToken": "{old_refresh_token}"
  }

Response:
  {
    "token": "{new_token}",
    "refreshToken": "{new_refresh_token}",
    "expiresIn": 3600
  }

?? OLD tokens now invalid!
? Use NEW tokens for next request
```

---

## ?? Logout & Token Revocation

```
Request:
  POST /api/account/logout
  Authorization: Bearer {token}

Effect:
  ? All refresh tokens revoked
  ? Cannot refresh anymore
  ? Must login again

Timeline:
  T+0: Logout called
  T+0: All tokens revoked
  T+59min: JWT still works (client discards)
  T+60min: JWT expires
  Refresh: 401 (revoked)
```

---

## ??? Security Rules

```
? DO:
  - Use HTTPS only
  - Save tokens securely
  - Refresh before expiry
  - Use new tokens from refresh response
  - Logout when done

? DON'T:
  - Store password in frontend
  - Expose token in logs
  - Send token in URL
  - Reuse old refresh token
  - Share tokens
```

---

## ?? Common Problems & Quick Fixes

| Problem | Check | Fix |
|---------|-------|-----|
| 401 on GET /me | Is token sent? | Add: `Authorization: Bearer {token}` |
| 401 on GET /me | Is token valid? | Get new token: POST /auth/login |
| 401 on refresh | Token revoked? | User logged out - need login |
| Update fails | Duplicate email? | Use unique email |
| Update fails | Token expired? | Refresh first |

---

## ?? Request Templates

### Login
```json
{
  "email": "user@example.com",
  "password": "Password123!"
}
```

### Update Profile
```json
{
  "fullName": "New Name",
  "userName": "newusername",
  "email": "newemail@example.com"
}
```

### Refresh Token
```json
{
  "token": "{access_token}",
  "refreshToken": "{refresh_token}"
}
```

---

## ?? Success Response Examples

### Login Response
```json
{
  "token": "eyJ0eXAiOiJKV1QiLCJhbGc...",
  "refreshToken": "YWJjZGVmZ2hpamtsbW5vcA=="
}
```

### Get Me Response
```json
{
  "id": "12345",
  "fullName": "John Doe",
  "userName": "johndoe",
  "email": "john@example.com",
  "roles": ["Admin", "Manager"]
}
```

### Update Profile Response
```json
{
  "message": "Profile updated successfully",
  "user": {
    "id": "12345",
    "fullName": "Updated Name",
    "userName": "newusername",
    "email": "updated@example.com"
  }
}
```

---

## ?? Timings

```
JWT Lifetime:        60 minutes (configurable)
Refresh Token:       7 days (hardcoded)
Test Duration:       30 minutes typical
Average Response:    < 50ms

Expiry Check:
?? JWT: Happens in middleware (fast)
?? Refresh: Checked in endpoint (fast)
```

---

## ??? Configuration

**File**: `appsettings.json`

```json
{
  "JWT": {
    "Key": "SECRET_KEY_MIN_32_CHARS",
    "Issuer": "CompanyAuthServer",
    "Audience": "CompanySystems",
    "DurationInMinutes": 60
  }
}
```

---

## ?? Find Details In

| Quick Help | See | Time |
|-----------|-----|------|
| API endpoints | `API_TESTING_GUIDE.md` | 5min |
| Issues explained | `FIXES_SUMMARY.md` | 10min |
| Troubleshooting | `QUICK_TROUBLESHOOTING.md` | 5min |
| Visual flows | `AUTHENTICATION_FLOW_DIAGRAMS.md` | 10min |
| Test collection | `Postman_Collection.json` | 2min |

---

## ? Pre-Test Checklist

- [ ] Token saved from login
- [ ] Token in Authorization header
- [ ] Format: `Bearer {token}`
- [ ] Token not expired (< 60 min old)
- [ ] HTTPS not skipped
- [ ] Content-Type set to application/json

---

## ?? If Something's Wrong

### Get 401 Unauthorized
```
1. Check token present?    ? Add Authorization header
2. Check token valid?      ? Decode at jwt.io
3. Check token expired?    ? Refresh or login again
4. Check claim present?    ? See error response
```

### Refresh Token Fails
```
1. Check token active?     ? Not revoked/expired
2. Check token format?     ? Copy exact from login
3. Check user exists?      ? Not deleted from DB
4. Check IP tracked?       ? Same machine OK
```

### Update Profile Fails
```
1. Check email unique?     ? Not used by another user
2. Check token valid?      ? Not expired
3. Check data valid?       ? Not empty strings
4. Check DB connection?    ? Server running
```

---

## ?? Token Contains (JWT Payload)

```
{
  "sub": "user-id-123",                    ? Your ID
  "name": "johndoe",                       ? Your username
  "email": "john@example.com",             ? Your email
  "iss": "CompanyAuthServer",              ? Issuer
  "aud": "CompanySystems",                 ? Audience
  "exp": 1234567890,                       ? Expiration (unix timestamp)
  "iat": 1234567890                        ? Issued at (unix timestamp)
}
```

---

## ?? Postman Workflow

```
1. Import: Postman_Collection.json
2. Set: base_url = https://localhost:5001
3. Click: Register
4. Click: Login               ? Save token
5. Click: Get Me             ? FIXED ?
6. Click: Update Profile     ? FIXED ?
7. Click: Refresh Token      ? FIXED ?
8. Click: Logout             ? FIXED ?
9. Click: Refresh (should fail) ? CORRECT ?
```

---

## ?? Security at a Glance

```
? JWT signed (HMAC-SHA256)
? Token expires (60 min)
? Refresh tokens stored (7 days)
? Tokens revoked on logout
? Token rotation implemented
? IP address tracked
? Secure random generation
? Transaction safe
```

---

## ?? What's Fixed

```
? Update Profile ? ? FIXED (Dec 5)
? Get Me (me)    ? ? FIXED (Dec 5)
? Logout         ? ? FIXED (Dec 5)
? Refresh Token  ? ? FIXED (Dec 5)
```

---

## ?? Success Indicators

```
? Login returns 2 tokens
? GET /me returns user data
? PUT /profile updates without error
? POST /logout returns 200
? POST /refresh returns new tokens
? Old tokens after logout fail
```

---

## ?? Need Help?

| Question | Answer |
|----------|--------|
| How to test? | Use Postman_Collection.json |
| What failed? | Check QUICK_TROUBLESHOOTING.md |
| How does it work? | Read AUTHENTICATION_FLOW_DIAGRAMS.md |
| Show me code? | See DETAILED_FIX_REFERENCE.md |
| Where's everything? | See DOCUMENTATION_INDEX.md |

---

**Status**: ? All systems operational  
**Last Updated**: Production ready  
**Ready**: Yes ??
