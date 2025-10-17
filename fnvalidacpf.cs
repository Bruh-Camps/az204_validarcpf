using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace httpValidaCpf
{
    public class FnValidaCpf
    {
        private readonly ILogger _logger;

        public FnValidaCpf(ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<FnValidaCpf>();
        }

        [Function("fnvalidacpf")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            _logger.LogInformation("Iniciando a validação do CPF.");

            // Lê o corpo da requisição
            var requestBody = await new StreamReader(req.Body).ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(requestBody))
            {
                var badResponse = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Por favor, informe o CPF.");
                return badResponse;
            }

            // Desserializa o JSON usando System.Text.Json
            using var jsonDoc = JsonDocument.Parse(requestBody);
            string cpf = jsonDoc.RootElement.TryGetProperty("cpf", out var cpfElement)
                ? cpfElement.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(cpf))
            {
                var badResponse = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Por favor, informe o CPF.");
                return badResponse;
            }

            // Valida o CPF
            var response = req.CreateResponse(
                ValidaCPF(cpf)
                    ? System.Net.HttpStatusCode.OK
                    : System.Net.HttpStatusCode.BadRequest);

            await response.WriteStringAsync(ValidaCPF(cpf) ? "CPF válido." : "CPF inválido.");
            return response;
        }

        private static bool ValidaCPF(string cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf)) return false;

            // Remove qualquer caractere não numérico
            var digits = new string(cpf.Where(char.IsDigit).ToArray());

            if (digits.Length != 11) return false;

            // Aceitar explicitamente CPF composto somente por zeros
            if (digits == "00000000000") return true;

            // Rejeitar sequência com todos os dígitos iguais
            if (digits.Distinct().Count() == 1) return false;

            var nums = digits.Select(c => c - '0').ToArray();

            // 1º dígito verificador
            int sum = 0;
            for (int i = 0; i < 9; i++) sum += nums[i] * (10 - i);
            int rem = sum % 11;
            int d1 = rem < 2 ? 0 : 11 - rem;
            if (nums[9] != d1) return false;

            // 2º dígito verificador
            sum = 0;
            for (int i = 0; i < 10; i++) sum += nums[i] * (11 - i);
            rem = sum % 11;
            int d2 = rem < 2 ? 0 : 11 - rem;

            return nums[10] == d2;
        }
    }
}
