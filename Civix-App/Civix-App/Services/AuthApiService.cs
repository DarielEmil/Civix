using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace CivixApp.Services
{
    internal sealed class AuthApiService
    {
        private readonly HttpClient client;
        private readonly Uri baseAddress;
        private readonly object sessionLock = new object();
        private string accessToken;
        private int sessionVersion;

        internal AuthApiService(HttpClient client, Uri baseAddress)
        {
            this.client = client;
            this.baseAddress = baseAddress;
        }

        internal Task<UserProfile> RegisterAsync(string fullName, string email, string password, string location) =>
            SendAsync<UserProfile>("auth/register", HttpStatusCode.Created,
                new Credentials { FullName = fullName, Email = email, Password = password, Location = location });

        internal async Task LoginAsync(string email, string password)
        {
            int version;
            lock (sessionLock)
            {
                version = ++sessionVersion;
            }

            var response = await SendAsync<TokenResponse>("auth/login", HttpStatusCode.OK,
                new Credentials { Email = email, Password = password }).ConfigureAwait(false);
            if (!string.Equals(response.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(response.AccessToken) ||
                response.AccessToken.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
            {
                throw new AuthApiException("La API no devolvió un token de sesión válido.");
            }

            lock (sessionLock)
            {
                if (version != sessionVersion)
                {
                    throw new AuthApiException("La sesión cambió. Vuelve a iniciar sesión.");
                }

                accessToken = response.AccessToken;
            }
        }

        internal Task<UserProfile> GetCurrentUserAsync()
        {
            string token;
            lock (sessionLock)
            {
                token = accessToken;
            }

            if (token == null)
            {
                throw new AuthApiException("Inicia sesión para consultar tu perfil.");
            }

            return SendAsync<UserProfile>("auth/me", HttpStatusCode.OK, token: token);
        }

        internal string GetAccessToken()
        {
            lock (sessionLock)
            {
                return accessToken;
            }
        }

        internal void SignOut()
        {
            lock (sessionLock)
            {
                sessionVersion++;
                accessToken = null;
            }
        }

        private async Task<T> SendAsync<T>(string path, HttpStatusCode expectedStatus,
            Credentials credentials = null, string token = null) where T : class
        {
            if (baseAddress == null)
            {
                throw new AuthApiException("La dirección de la API no está configurada o no es válida.");
            }

            var accountCreated = false;
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            using (var request = new HttpRequestMessage(credentials == null ? HttpMethod.Get : HttpMethod.Post,
                new Uri(baseAddress, path)))
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (credentials != null)
                {
                    using (var buffer = new MemoryStream())
                    {
                        new DataContractJsonSerializer(typeof(Credentials)).WriteObject(buffer, credentials);
                        request.Content = new ByteArrayContent(buffer.ToArray());
                    }
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                }
                if (token != null)
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                try
                {
                    using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
                        timeout.Token).ConfigureAwait(false))
                    {
                        if (response.StatusCode != expectedStatus)
                        {
                            throw new AuthApiException(GetHttpError(response.StatusCode, path));
                        }

                        accountCreated = expectedStatus == HttpStatusCode.Created;
                        if (response.Content == null)
                        {
                            throw new SerializationException();
                        }

                        using (var body = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (var buffer = new MemoryStream())
                        {
                            await body.CopyToAsync(buffer, 8192, timeout.Token).ConfigureAwait(false);
                            buffer.Position = 0;
                            var result = (T)new DataContractJsonSerializer(typeof(T)).ReadObject(buffer);
                            return result ?? throw new SerializationException();
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    var message = path == "auth/register" && !accountCreated ?
                        "La API tardó demasiado en responder. Si ya se creó tu cuenta, intenta iniciar sesión." :
                        "La API tardó demasiado en responder. Inténtalo de nuevo.";
                    throw new AuthApiException(message, accountCreated);
                }
                catch (Exception exception) when (exception is HttpRequestException || exception is IOException)
                {
                    var message = path == "auth/register" && !accountCreated ?
                        "No pudimos confirmar el registro. Revisa tu conexión; si ya se creó tu cuenta, intenta iniciar sesión." :
                        "No se pudo conectar con la API. Revisa tu conexión e inténtalo de nuevo.";
                    throw new AuthApiException(message, accountCreated);
                }
                catch (Exception exception) when (exception is SerializationException || exception is XmlException)
                {
                    throw new AuthApiException("La API devolvió una respuesta que no se pudo leer.", accountCreated);
                }
            }
        }

        private static string GetHttpError(HttpStatusCode status, string path)
        {
            switch (status)
            {
                case HttpStatusCode.BadRequest:
                case (HttpStatusCode)422:
                    return path == "auth/register" ?
                        "Revisa el correo, el nombre y la ubicación (hasta 120 caracteres), y la contraseña (8 a 128 caracteres)." :
                        "La API rechazó los datos de la solicitud.";
                case HttpStatusCode.Unauthorized:
                    return path == "auth/login" ? "El correo o la contraseña no son correctos." :
                        "La sesión no es válida. Vuelve a iniciar sesión.";
                case HttpStatusCode.Forbidden:
                    return "La API no permite realizar esta operación.";
                case HttpStatusCode.Conflict:
                    return path == "auth/register" ?
                        "Ya existe una cuenta con ese correo. Inicia sesión." : "La solicitud generó un conflicto.";
                case (HttpStatusCode)429:
                    return "Hubo demasiados intentos. Espera un momento y vuelve a intentarlo.";
                default:
                    return $"La API no pudo completar la solicitud (HTTP {(int)status}).";
            }
        }

        [DataContract]
        private sealed class Credentials
        {
            [DataMember(Name = "full_name", EmitDefaultValue = false)]
            public string FullName { get; set; }

            [DataMember(Name = "email")]
            public string Email { get; set; }

            [DataMember(Name = "password")]
            public string Password { get; set; }

            [DataMember(Name = "location", EmitDefaultValue = false)]
            public string Location { get; set; }
        }

        [DataContract]
        private sealed class TokenResponse
        {
            [DataMember(Name = "access_token", IsRequired = true)]
            public string AccessToken { get; set; }

            [DataMember(Name = "token_type", IsRequired = true)]
            public string TokenType { get; set; }
        }
    }
}
