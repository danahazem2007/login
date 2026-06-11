# ? Quick Troubleshooting Guide

## Issue: "401 Unauthorized" on Protected Endpoints

### Endpoint: GET /api/account/me
### Endpoint: PUT /api/account/update-profile  
### Endpoint: POST /api/account/logout

**Checklist:**
```
? Is Authorization header present?
  Format: "Authorization: Bearer {token}"

? Is token format correct?
  Should be: Bearer <jwt-token-here>
  NOT: Bearer: <token> (extra colon)
  NOT: {token} (with curly braces)

? Has token expired?
  Default: 60 minutes
  Check: JWT:DurationInMinutes in appsettings.json

? Is token valid?
  Try: Decode JWT at jwt.io
  Check: iss, aud, exp claims match appsettings.json

? Does token include claims?
  Must have: sub (subject/user ID)
  Must have: iat (issued at)
  Must have: exp (expiration)
```

**Debug Response Example:**
```json
{
  "message": "User ID not found in token",
  "availableClaims": [
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier=user-id-123",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name=johndoe",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress=john@example.com"
  ]
}
```

**If you see claims listed**: The token IS valid, but ClaimTypes.NameIdentifier might have namespace issues (this is usually fine and system handles it).

---

## Issue: "Invalid refresh token" on Token Refresh

### Endpoint: POST /api/account/refresh-token

**Possible Causes:**

| Error | Cause | Solution |
|-------|-------|----------|
| "Refresh token not found" | Token doesn't exist in DB | Re-login to get new refresh token |
| "Refresh token is expired or revoked" | Token used after logout | Re-login |
| "Refresh token is expired or revoked" | 7+ days old | Re-login (tokens expire every 7 days) |
| "Refresh token is expired or revoked" | Token already used for refresh | Use the NEW refresh token from last response |

**Remember: Token Rotation!**
```
Each refresh issues a NEW token.
Old token becomes invalid after refresh.

? DON'T: Reuse old refresh token
? DO: Use new refresh token from response
```

---

## Issue: Update Profile Fails

### Endpoint: PUT /api/account/update-profile

**Common Errors:**

| Error | Cause | Solution |
|-------|-------|----------|
| "Failed to update profile" | Duplicate email/username | Use unique values |
| "Failed to update profile" | Empty string sent | Send null instead of "" |
| "Unauthorized" | No token provided | Add Authorization header |
| "Unauthorized" | Invalid token | Re-login for new token |

**Request Format:**
```json
{
  "fullName": "New Name",       // optional, can be null
  "userName": "newusername",    // optional, can be null
  "email": "newemail@test.com"  // optional, can be null
}
```

**Note**: At least one field should be non-empty. All fields are optional but at least one should have a value.

---

## Issue: Database Not Updated

### Check Database Connection

```
1. Open appsettings.json
2. Verify ConnectionString: "DefaultConnection"
3. Check SQL Server is running:
   - Open SQL Server Management Studio (SSMS)
   - Try to connect to: DESKTOP-KB9MHJK
   - Navigate to: CompanyAuthDB

4. If database doesn't exist:
   - Run: dotnet ef database update
   - This creates tables from migrations
```

**If tables are empty after requests:**
```
1. Check Program.cs UseAuthentication() runs before UseAuthorization()
2. Restart the application
3. Try again
4. Check SQL for data:
   SELECT * FROM AspNetUsers;
   SELECT * FROM RefreshTokens;
```

---

## JWT Token Structure

**Header (Algorithm & Type):**
```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

**Payload (Claims):**
```json
{
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier": "user-id",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "johndoe",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress": "john@example.com",
  "iss": "CompanyAuthServer",
  "aud": "CompanySystems",
  "exp": 1234567890,
  "iat": 1234567890
}
```

**Verification**: Token signed with secret key (appsettings.json ? JWT:Key)

---

## Testing Flow

### 1. Fresh Start
```bash
# Register
POST /api/auth/register
{
  "fullName": "Test User",
  "userName": "testuser",
  "email": "test@example.com",
  "password": "Password123!"
}
Response ? UserId
```

### 2. Get Tokens
```bash
# Login
POST /api/auth/login
{
  "email": "test@example.com",
  "password": "Password123!"
}
Response ? token + refreshToken
SAVE THESE!
```

### 3. Verify Token Works
```bash
# Get current user
GET /api/account/me
Headers: Authorization: Bearer {token}
Response ? User data ?
```

### 4. Update Profile
```bash
# Update
PUT /api/account/update-profile
Headers: Authorization: Bearer {token}
Body: {
  "fullName": "Updated Name",
  "userName": "updateduser",
  "email": "updated@example.com"
}
Response ? Updated user ?
```

### 5. Before Token Expires
```bash
# Refresh
POST /api/account/refresh-token
Body: {
  "token": "{current_token}",
  "refreshToken": "{current_refreshToken}"
}
Response ? new_token + new_refreshToken
SAVE NEW TOKENS!
```

### 6. Use New Token
```bash
# Verify new token works
GET /api/account/me
Headers: Authorization: Bearer {new_token}
Response ? User data ?
```

### 7. Logout
```bash
# Logout
POST /api/account/logout
Headers: Authorization: Bearer {new_token}
Response ? "Logged out successfully" ?
```

### 8. Try Old Tokens
```bash
# Try to refresh with old token
POST /api/account/refresh-token
Body: {
  "token": "{old_token}",
  "refreshToken": "{old_refreshToken}"
}
Response ? 401 "Refresh token is expired or revoked" ?
(This is correct - logout revoked all tokens)
```

---

## Configuration Quick Reference

**appsettings.json:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=YOUR_DB;Trusted_Connection=True"
  },
  "JWT": {
    "Key": "YOUR_SECRET_KEY_AT_LEAST_32_CHARS",
    "Issuer": "YourCompanyName",
    "Audience": "YourCompanyUsers",
    "DurationInMinutes": 60
  }
}
```

**To change token lifetime:**
- Set `JWT:DurationInMinutes` to desired value
- Examples: 30 (30 min), 120 (2 hours), 1440 (24 hours)
- Refresh token lifetime: 7 days (hardcoded, modify if needed)

---

## Common HTTP Status Codes

| Code | Meaning | Endpoint |
|------|---------|----------|
| 200 | Success | All successful requests |
| 400 | Bad Request | Invalid input/format |
| 401 | Unauthorized | Missing/invalid token |
| 403 | Forbidden | Permission denied |
| 404 | Not Found | User/resource not found |
| 500 | Server Error | Database/system error |

---

## Tools for Debugging

### 1. JWT.io
- Paste token at https://jwt.io
- Decode and verify claims
- Check expiration time

### 2. Postman
- Environment variables for token management
- Pre-request scripts to extract tokens
- Response body parsing

### 3. Visual Studio
- Set breakpoints in controllers
- Debug step-by-step
- Inspect User.Claims in watch window

### 4. SQL Server Management Studio
- Query AspNetUsers table
- Check RefreshTokens table
- Verify data persistence

### 5. Browser DevTools
- Network tab ? Requests
- Check Authorization headers
- See response codes

---

## Quick Command Reference

```bash
# Run application
dotnet run

# Build only
dotnet build

# Create migration
dotnet ef migrations add MigrationName

# Update database
dotnet ef database update

# Revert last migration
dotnet ef database update PreviousMigrationName

# Drop database
dotnet ef database drop
```

---

## Enable Detailed Logging

**In appsettings.Development.json:**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Debug",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  }
}
```

This shows:
- SQL queries executed
- Entity Framework activities
- ASP.NET Core request processing

---

## Still Having Issues?

**Check these files:**

1. ? `FIXES_SUMMARY.md` - What was fixed
2. ? `API_TESTING_GUIDE.md` - Detailed endpoint documentation
3. ? `Postman_Collection.json` - Import and test immediately
4. ? Code comments in AccountController.cs and AuthController.cs

**Restart application** after making changes:
- Stop debugger
- Close and reopen
- Clean & Rebuild solution
- Run again

---

**Last Updated**: Post-fix verification  
**Status**: ? Ready for production testing
