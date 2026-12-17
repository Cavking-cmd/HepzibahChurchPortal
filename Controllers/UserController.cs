using System.Security.Claims;
using ChurchPortal.AuthService;
using ChurchPortal.Core.Dtos.UserDtos;
using ChurchPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ChurchPortal.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private Guid CurrentUserId =>
            Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

        private readonly IUserService _userService;
        private readonly IAuthService _authService;

        public UserController(IUserService userService, IAuthService authService)
        {
            _userService = userService;
            _authService = authService;
        }

        [Authorize(Roles = "AccountsAdmin,Admin")]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequestModel model)
        {
            var result = await _userService.RegisterAsync(model);
            if (result.Status)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        /// <summary>
        /// Public member sign-up. Always creates a ChurchMember; there is no role field.
        /// Returns a token so the new member is signed in straight away.
        /// </summary>
        [AllowAnonymous]
        [EnableRateLimiting("signup")]
        [HttpPost("signup")]
        public async Task<IActionResult> SignUp([FromBody] SignUpRequestModel model)
        {
            var result = await _userService.SignUpAsync(model);
            if (!result.Status || result.Data == null)
            {
                return BadRequest(result);
            }

            var token = _authService.GenerateToken(result.Data);
            return Ok(new
            {
                message = result.Message,
                token,
                user = result.Data
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestModel model)
        {
            var result = await _userService.LoginAsync(model);
            if (result.Status && result.Data != null)
            {
                string token = _authService.GenerateToken(result.Data);
                return Ok(new
                {
                    message = result.Message,
                    token = token,
                    user = result.Data
                });
            }

            return Unauthorized(result);
        }

        [Authorize(Roles = "AccountsAdmin,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _userService.GetAllAsync();
            if (result.Status)
            {
                return Ok(result);
            }
            return BadRequest(result);
        }

        [Authorize(Roles = "AccountsAdmin,Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var result = await _userService.DeleteAsync(id);
            if (result)
            {
                return NoContent();
            }

            return NotFound(new { Message = "User not found." });
        }

        /// <summary>Changes an existing user's roles (for a promotion or change of duty).</summary>
        [Authorize(Roles = "AccountsAdmin,Admin")]
        [HttpPut("{id}/roles")]
        public async Task<IActionResult> UpdateRoles(Guid id, [FromBody] UpdateUserRolesRequest model)
        {
            var result = await _userService.UpdateRolesAsync(id, model, CurrentUserId);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var result = await _userService.GetMeAsync(CurrentUserId);
            if (result.Status) return Ok(result.Data);
            return NotFound(result);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest model)
        {
            var result = await _userService.UpdateProfileAsync(CurrentUserId, model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        /// <summary>The signed-in member's e-Transfer email for reimbursements.</summary>
        [Authorize]
        [HttpPut("etransfer-email")]
        public async Task<IActionResult> UpdateETransferEmail([FromBody] UpdateETransferEmailRequest model)
        {
            var result = await _userService.UpdateETransferEmailAsync(CurrentUserId, model);
            return result.Status ? Ok(result) : BadRequest(result);
        }

        [Authorize]
        [HttpPut("email")]
        public async Task<IActionResult> UpdateEmail([FromBody] UpdateEmailRequest model)
        {
            var result = await _userService.UpdateEmailAsync(CurrentUserId, model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [Authorize]
        [HttpPut("password")]
        public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordRequest model)
        {
            var result = await _userService.UpdatePasswordAsync(CurrentUserId, model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest model)
        {
            var result = await _userService.ForgotPasswordAsync(model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest model)
        {
            var result = await _userService.ResetPasswordAsync(model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [AllowAnonymous]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest model)
        {
            var result = await _userService.VerifyEmailAsync(model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [Authorize]
        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification([FromBody] ResendVerificationRequest? model)
        {
            var result = await _userService.ResendVerificationAsync(CurrentUserId, model);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }

        [Authorize(Roles = "Admin,AccountsAdmin")]
        [HttpGet("email-status")]
        public IActionResult EmailStatus()
        {
            return Ok(_userService.GetEmailStatus());
        }

        [Authorize]
        [HttpPost("test-email")]
        public async Task<IActionResult> TestEmail()
        {
            var result = await _userService.SendTestEmailAsync(CurrentUserId);
            if (result.Status) return Ok(result);
            return BadRequest(result);
        }
    }
}
