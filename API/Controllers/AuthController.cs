using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using API.Entities;
using API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace API.Controllers
{
    /// <summary>
    /// Контроллер аутентификации и получения профиля текущего пользователя.
    /// </summary>
    [Route("api/auth")]
    public class AuthController(DbRch2027FdbContext db, IConfiguration config) : BaseApiController
    {
        public record LoginRequest(string Email, string Password);

        /// <summary>
        /// Выполняет вход пользователя по Email и паролю, возвращая JWT-токен и данные профиля.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(ApiResponse<object>.Fail("Email и пароль обязательны", "VALIDATION_ERROR"));

            // Поиск пользователя в БД с подгрузкой роли и цеха
            var user = await db.Users
                .Include(u => u.Role)
                .Include(u => u.Workshop)
                .FirstOrDefaultAsync(u => u.Email == request.Email);

            // Проверка существования, активности учетной записи и корректности хеша пароля
            if (user == null || user.IsActive == 0 || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return Unauthorized(ApiResponse<object>.Fail("Неверный Email или пароль", "UNAUTHORIZED"));

            // Формирование списка утверждений (claims) для JWT-токена
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.Code)
            };

            if (user.WorkshopId.HasValue)
                claims.Add(new Claim("workshop_id", user.WorkshopId.Value.ToString()));

            if (user.BrigadeId.HasValue)
                claims.Add(new Claim("brigade_id", user.BrigadeId.Value.ToString()));

            // Генерация и подпись JWT-токена
            var jwtKey = config["Jwt:Key"] ?? "SuperSecretKeyForToirProfChampionship2027_Min32Chars!";
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"] ?? "ToirProfApi",
                audience: config["Jwt:Audience"] ?? "ToirProfClients",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(int.Parse(config["Jwt:AccessTokenMinutes"] ?? "60")),
                signingCredentials: creds
            );

            var responseData = new
            {
                access_token = new JwtSecurityTokenHandler().WriteToken(token),
                refresh_token = Guid.NewGuid().ToString("N"),
                user = new
                {
                    user.Id,
                    full_name = $"{user.Surname} {user.FirstName} {user.Patronymic}".Trim(),
                    role = user.Role.Code,
                    role_name = user.Role.RoleName,
                    workshop_id = user.WorkshopId,
                    workshop_name = user.Workshop?.WorkshopName
                }
            };

            return Ok(ApiResponse<object>.Ok(responseData, "Успешный вход в систему"));
        }

        /// <summary>
        /// Возвращает актуальную информацию о текущем авторизованном пользователе.
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var user = await db.Users
                .Include(u => u.Role)
                .Include(u => u.Workshop)
                .FirstOrDefaultAsync(u => u.Id == CurrentUserId);

            if (user == null)
                return NotFound(ApiResponse<object>.Fail("Пользователь не найден", "NOT_FOUND"));

            return Ok(ApiResponse<object>.Ok(new
            {
                user.Id,
                user.Email,
                full_name = $"{user.Surname} {user.FirstName} {user.Patronymic}".Trim(),
                role = user.Role.Code,
                role_name = user.Role.RoleName,
                workshop_id = user.WorkshopId,
                workshop_name = user.Workshop?.WorkshopName
            }));
        }
    }
}
