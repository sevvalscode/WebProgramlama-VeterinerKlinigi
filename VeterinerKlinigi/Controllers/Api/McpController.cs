using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/mcp")]
    [IgnoreAntiforgeryToken] // Makineden makineye (LLM -> Sunucu) JSON-RPC istekleri tarayıcı CSRF çerezi taşımaz
    [Produces("application/json")]
    public class McpController : ControllerBase
    {
        private readonly IMcpTokenService _tokenService;
        private readonly IMcpSunucuServisi _mcpSunucuServisi;

        public McpController(IMcpTokenService tokenService, IMcpSunucuServisi mcpSunucuServisi)
        {
            _tokenService = tokenService;
            _mcpSunucuServisi = mcpSunucuServisi;
        }

        // Tarayıcıdan GET /api/mcp açıldığında bilgilendirme döner
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Bilgilendirme()
        {
            return Ok(new
            {
                sunucu = "PatiVet-Klinik-MCP",
                protokol = "MCP / JSON-RPC 2.0",
                kullanim = "POST /api/mcp",
                kimlikDogrulama = "Kişisel işlemler için HTTP başlığına 'X-Mcp-Token: <token>' ekleyiniz."
            });
        }

        // Ana MCP JSON-RPC 2.0 Uç Noktası: POST /api/mcp
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> IstekAl([FromBody] McpJsonRpcRequest? request)
        {
            if (request == null || request.Jsonrpc != "2.0" || string.IsNullOrWhiteSpace(request.Method))
            {
                return BadRequest(new McpJsonRpcResponse
                {
                    Id = request?.Id,
                    Error = new McpJsonRpcError
                    {
                        Code = -32600,
                        Message = "Geçersiz JSON-RPC 2.0 isteği."
                    }
                });
            }

            // 1. Öncelik: HTTP başlığındaki kriptografik X-Mcp-Token (veya Authorization: Bearer)
            string? hamToken = Request.Headers["X-Mcp-Token"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(hamToken))
            {
                var authHeader = Request.Headers.Authorization.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(authHeader) &&
                    authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    hamToken = authHeader;
                }
            }

            string? authenticatedUserId = null;

            if (!string.IsNullOrWhiteSpace(hamToken))
            {
                // Fail-Closed Kuralı: Başlıkta token gönderilmişse geçerli olmak zorundadır;
                // süresi dolmuş veya manipüle edilmişse isteği anında 401 ile keseriz.
                authenticatedUserId = _tokenService.TokenDogrulaVeUserIdGetir(hamToken);
                if (authenticatedUserId == null)
                {
                    return Unauthorized(new McpJsonRpcResponse
                    {
                        Id = request.Id,
                        Error = new McpJsonRpcError
                        {
                            Code = -32001,
                            Message = "Geçersiz veya süresi dolmuş X-Mcp-Token."
                        }
                    });
                }
            }
            else if (User.Identity?.IsAuthenticated == true)
            {
                // 2. Alternatif: Kullanıcı tarayıcı oturumu açıkken doğrudan test ediyorsa kimliğini çerezden al
                authenticatedUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            }

            var response = await _mcpSunucuServisi.IstegiIsleAsync(request, authenticatedUserId);

            // Bildirim (notification) isteklerinde JSON-RPC 2.0 gereği 204 No Content dönülür
            if (response == null)
                return NoContent();

            return Ok(response);
        }
    }
}
