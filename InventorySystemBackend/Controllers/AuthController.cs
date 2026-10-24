using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AccountDTOs;
using InventorySystemBackend.DTOs.AuthDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.AuthServices;
using InventorySystemBackend.Services.LoginServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly LoginService loginService;
        private readonly OTPService otpService;
        private readonly ForgotPasswordService forgotPasswordService;
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;

        public AuthController(LoginService loginService, OTPService otpService, ForgotPasswordService forgotPasswordService, DatabaseContext dbContext, NotificationService notificationService)
        {
            this.loginService = loginService;
            this.otpService = otpService;
            this.forgotPasswordService = forgotPasswordService;
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO dto)
        {
            var result = await loginService.Login(dto);

            if (!result.Success)
                return Unauthorized(result.Message);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("OTP")]
        public async Task<IActionResult> OTP(OTPDTO dto)
        {
            var result = await otpService.VerifyOTP(dto);

            if (result == null)
                return Unauthorized("Invalid or expired OTP.");

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("send-forgot-password-otp")]
        public async Task<IActionResult> SendOtp([FromBody] ForgotPasswordDTO dto)
        {
            var result = await forgotPasswordService.SendForgotPasswordOtpAsync(dto.Email);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);

        }

        [AllowAnonymous]
        [HttpPost("verify-forgot-password-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] ForgotPasswordOTPDTO dto)
        {
            var resetToken = await otpService.VerifyOtpForPasswordResetAsync(dto);

            if (!resetToken.Success)
                return Unauthorized(resetToken.Message);

            return Ok(new { token = resetToken.Data, message = "OTP verified successfully." });
        }

        [AllowAnonymous]
        [HttpPost("reset")]
        public async Task<IActionResult> ResetPassword([FromBody] ChangePasswordDTO dto)
        {
            var result = await forgotPasswordService.ChangePassword(dto);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("register-token")]
        public async Task<IActionResult> RegisterToken([FromBody] RegisterTokenDTO dto)
        {
            var claims = new ClaimsGetter(User);

            if (!int.TryParse(claims.EmployeeId, out var employeeId))
                return BadRequest("Invalid employee ID");

            var employee = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

            if (employee == null)
                return NotFound("Employee not found");

            employee.FcmToken = dto.Token;
            await dbContext.SaveChangesAsync();

            return Ok(dto.Token);
        }

        [AllowAnonymous]
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ForgotPasswordDTO dto)
        {
            var result = await otpService.RegenerateOtpAsync(dto.Email);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }
    }
}