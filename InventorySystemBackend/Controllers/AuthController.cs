using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Data;
using Microsoft.AspNetCore.Authorization;
using InventorySystemBackend.Services.LoginServices;
using InventorySystemBackend.DTOs.LoginDTOs;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // <-- Reverted to include "api/" to match the new .env global prefix
    public class AuthController : ControllerBase
    {
        private readonly LoginService loginService;
        private readonly OTPService otpService;

        public AuthController(LoginService loginService, OTPService otpService)
        {
            this.loginService = loginService;
            this.otpService = otpService;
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
    }
}