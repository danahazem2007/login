# Authentication API Testing Guide

## Issues Fixed

### 1. **Update Profile, Get Current User, Logout, Refresh Token Not Working**
   - **Root Cause**: JWT claims extraction issues and token validation problems
   - **Fixes Applied**:
     - ? Added proper error handling with detailed claim debugging
     - ? Fixed timezone inconsistency (`DateTime.Now` ? `DateTime.UtcNow`)
     - ? Enhanced error messages to show available claims when extraction fails
     - ? Added try-catch blocks for better error tracking
     - ? Fixed refresh token update logic (was not updating revoked token)
     - ? Added proper `RandomNumberGenerator` import

---

## API Endpoints Testing

### 1. **Register**
```
POST /api/auth/register
Content-Type: application/json

{
  "fullName": "John Doe",
  "userName": "johndoe",
  "email": "john@example.com",
  "password": "Password123!"
}

Response (201):
{
  "message": "User created",
  "userId": "unique-user-id"
}
```

---

### 2. **Login** ? (Get Access & Refresh Token)
```
POST /api/auth/login
Content-Type: application/json

{
  "email": "john@example.com",
  "password": "Password123!"
}

Response (200):
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64EncodedRefreshToken=="
}
```

**Important**: Save both `token` and `refreshToken` for later use.

---

### 3. **Get Current User (Me)** ? [FIXED]
```
GET /api/account/me
Authorization: Bearer {token}
Content-Type: application/json

Response (200):
{
  "id": "unique-user-id",
  "fullName": "John Doe",
  "userName": "johndoe",
  "email": "john@example.com",
  "roles": ["Admin", "Manager"]
}

Error Response (401):
{
  "message": "User ID not found in token",
  "availableClaims": [
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier=user-id",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name=johndoe",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress=john@example.com"
  ]
}
```

**Debugging**: If you get "User ID not found in token", check the response's `availableClaims` array.

---

### 4. **Update Profile** ? [FIXED]
```
PUT /api/account/update-profile
Authorization: Bearer {token}
Content-Type: application/json

{
  "fullName": "John Updated",
  "userName": "johnupdated",
  "email": "newemail@example.com"
}

Response (200):
{
  "message": "Profile updated successfully",
  "user": {
    "id": "unique-user-id",
    "fullName": "John Updated",
    "userName": "johnupdated",
    "email": "newemail@example.com"
  }
}

Error Response (500):
{
  "message": "An error occurred",
  "error": "exception message"
}
```

---

### 5. **Change Password**
```
POST /api/account/change-password
Authorization: Bearer {token}
Content-Type: application/json

{
  "currentPassword": "Password123!",
  "newPassword": "NewPassword456!"
}

Response (200):
{
  "message": "Password changed successfully"
}
```

---

### 6. **Forgot Password**
```
POST /api/account/forgot-password
Content-Type: application/json

{
  "email": "john@example.com"
}

Response (200):
{
  "email": "john@example.com",
  "token": "base64EncodedPasswordResetToken=="
}
```

**Note**: In production, this token should be sent via email, not returned in response.

---

### 7. **Reset Password**
```
POST /api/account/reset-password
Content-Type: application/json

{
  "email": "john@example.com",
  "token": "base64EncodedPasswordResetToken==",
  "newPassword": "NewPassword789!"
}

Response (200):
{
  "message": "Password has been reset"
}
```

---

### 8. **Refresh Token** ? [FIXED]
```
POST /api/account/refresh-token
Content-Type: application/json

{
  "token": "old-jwt-token",
  "refreshToken": "base64EncodedRefreshToken=="
}

Response (200):
{
  "message": "Token refreshed successfully",
  "token": "newJwtToken==",
  "refreshToken": "newRefreshToken==",
  "expiresIn": 3600
}

Error Response (401):
{
  "message": "Refresh token is expired or revoked"
}
```

---

### 9. **Logout** ? [FIXED]
```
POST /api/account/logout
Authorization: Bearer {token}
Content-Type: application/json

Response (200):
{
  "message": "Logged out successfully. All refresh tokens revoked."
}
```

**What happens**: All refresh tokens for this user are marked as revoked in DB. Client discards JWT.

---

### 10. **Add Role**
```
POST /api/account/roles
Content-Type: application/json

{
  "roleName": "Admin"
}

Response (200):
{
  "message": "Role created"
}
```

---

### 11. **Assign Role to User**
```
POST /api/account/assign-role
Content-Type: application/json

{
  "userId": "user-id-here",
  "roleName": "Admin"
}

Response (200):
{
  "message": "Role assigned"
}
```

---

### 12. **Get User Roles**
```
GET /api/account/user-roles/{userId}
Content-Type: application/json

Response (200):
{
  "userId": "user-id-here",
  "roles": ["Admin", "Manager"]
}
```

---

## Common Issues & Solutions

### Issue: "401 Unauthorized" on /me, /update-profile, /logout

**Cause**: JWT token not being sent or invalid.

**Solution**:
1. Ensure header format: `Authorization: Bearer {token}`
2. Check token expiration: 60 minutes by default (see `JWT:DurationInMinutes` in appsettings.json)
3. Check if claims match: Verify in debug response if claims are present

**Debug**:
- Response will show `availableClaims` array
- Look for `nameidentifier` claim

---

### Issue: Token not extracted in claims

**Debug response example**:
```json
{
  "message": "User ID not found in token",
  "availableClaims": [
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier=abc-123",
    ...
  ]
}
```

**Solution**: The claim IS there but with full namespace path. This is normal and should work with `ClaimTypes.NameIdentifier`.

---

### Issue: Refresh Token returning "token not found"

**Causes**:
1. Refresh token was already used/revoked
2. Refresh token expired (7 days)
3. User logged out (tokens revoked)

**Solution**: 
- Use the NEW refresh token from previous refresh response
- Implement token rotation: each refresh generates a new token
- Don't reuse old tokens

---

### Issue: Profile update fails

**Possible reasons**:
1. Duplicate `UserName` or `Email` in database
2. Null/empty strings (validation needed)
3. Database connection issues

**Solution**: Add validation to DTOs (see Validation Recommendations below)

---

## Validation Recommendations

### Update RegisterDto with Data Annotations:
```csharp
using System.ComponentModel.DataAnnotations;

public class RegisterDto
{
    [Required(ErrorMessage = "Full name is required")]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; }

    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string UserName { get; set; }

    [Required]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&])[A-Za-z\d@$!%*?&]{8,}$",
        ErrorMessage = "Password must contain uppercase, lowercase, number, and special character")]
    public string Password { get; set; }
}
```

---

## Testing Workflow

### Step 1: Register User
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "fullName": "Test User",
    "userName": "testuser",
    "email": "test@example.com",
    "password": "Password123!"
  }'
```

### Step 2: Login (Get tokens)
```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "test@example.com",
    "password": "Password123!"
  }'
```
Save `token` and `refreshToken` from response.

### Step 3: Get Current User
```bash
curl -X GET http://localhost:5000/api/account/me \
  -H "Authorization: Bearer {saved_token}"
```

### Step 4: Update Profile
```bash
curl -X PUT http://localhost:5000/api/account/update-profile \
  -H "Authorization: Bearer {saved_token}" \
  -H "Content-Type: application/json" \
  -d '{
    "fullName": "Updated Name",
    "userName": "updateduser",
    "email": "updated@example.com"
  }'
```

### Step 5: Refresh Token (Before expiration)
```bash
curl -X POST http://localhost:5000/api/account/refresh-token \
  -H "Content-Type: application/json" \
  -d '{
    "token": "{old_token}",
    "refreshToken": "{saved_refresh_token}"
  }'
```
Save new tokens.

### Step 6: Logout (Revoke all tokens)
```bash
curl -X POST http://localhost:5000/api/account/logout \
  -H "Authorization: Bearer {saved_token}"
```
After this, old tokens won't be refreshable.

---

## Database Schema

### RefreshToken Table
```sql
CREATE TABLE [RefreshTokens] (
    [Id] INT PRIMARY KEY IDENTITY(1,1),
    [Token] NVARCHAR(MAX) NOT NULL,
    [Expires] DATETIME2 NOT NULL,
    [Created] DATETIME2 NOT NULL,
    [CreatedByIp] NVARCHAR(50),
    [Revoked] DATETIME2 NULL,
    [RevokedByIp] NVARCHAR(50),
    [ReplacedByToken] NVARCHAR(MAX),
    [ApplicationUserId] NVARCHAR(450) NOT NULL,
    FOREIGN KEY ([ApplicationUserId]) REFERENCES [AspNetUsers]([Id])
);
```

---

## Security Checklist

- ? JWT tokens use HMAC-SHA256
- ? Tokens expire in 60 minutes (configurable)
- ? Refresh tokens stored in DB with expiry
- ? Refresh tokens can be revoked
- ? Token rotation on refresh (old token revoked)
- ? IP address tracked for token creation/revocation
- ?? TODO: Hash refresh tokens in production
- ?? TODO: Implement rate limiting
- ?? TODO: Send password reset tokens via email only

---

## Configuration (appsettings.json)

```json
{
  "JWT": {
    "Key": "YOUR_SUPER_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "YourAppName",
    "Audience": "YourAppUsers",
    "DurationInMinutes": 60
  }
}
```

---

## Next Steps

1. **Add FluentValidation** for complex validation rules
2. **Hash refresh tokens** with SHA256 before storing
3. **Implement email service** for password reset tokens
4. **Add rate limiting** to prevent brute force
5. **Move logic to services** (AuthService, TokenService)
6. **Add comprehensive logging**
7. **Add unit and integration tests**
