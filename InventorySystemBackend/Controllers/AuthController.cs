using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuthDTOs;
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

        public AuthController(LoginService loginService, OTPService otpService, ForgotPasswordService forgotPasswordService)
        {
            this.loginService = loginService;
            this.otpService = otpService;
            this.forgotPasswordService = forgotPasswordService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO dto)
        {
            var result = await loginService.Login(dto);

            if (result == null)
                return Unauthorized("Invalid credentials");

            return Ok(result);
        }

        //Currently disabled so that we don't have to constantly login with OTP
        /*
        [AllowAnonymous]
        [HttpPost("OTP")]
        public async Task<IActionResult> OTP(OTPDTO dto)
        {
            var result = await otpService.VerifyOTP(dto);

            if (result == null)
                return Unauthorized("Invalid or expired OTP.");

            return Ok(result);
        }
        */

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

            if (string.IsNullOrEmpty(resetToken))
                return Unauthorized(ServiceResult.Fail("Invalid or expired verification code."));

            return Ok(new { token = resetToken, message = "OTP verified successfully." });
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
    }
}