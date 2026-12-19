using System;
using System.Collections.Generic;
using System.IO;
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
    internal sealed class CivixApiService
    {
        private readonly HttpClient client;
        private readonly Uri baseAddress;
        private readonly AuthApiService auth;

        internal CivixApiService(HttpClient client, Uri baseAddress, AuthApiService auth)
        {
            this.client = client;
            this.baseAddress = baseAddress;
            this.auth = auth;
        }

        internal Task<List<CategoryDto>> GetCategoriesAsync() =>
            SendAsync<List<CategoryDto>>(HttpMethod.Get, "categories", HttpStatusCode.OK);

        internal Task<List<IncidentSummaryDto>> GetIncidentsAsync(long? categoryId = null, string status = null)
        {
            var query = new List<string>();
            if (categoryId.HasValue)
            {
                query.Add($"category_id={categoryId.Value}");
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                query.Add($"status={Uri.EscapeDataString(status)}");
            }

            var path = query.Count == 0 ? "incidents" : "incidents?" + string.Join("&", query);
            return SendAsync<List<IncidentSummaryDto>>(HttpMethod.Get, path, HttpStatusCode.OK);
        }

        internal Task<IncidentDetailDto> GetIncidentAsync(long incidentId) =>
            SendAsync<IncidentDetailDto>(HttpMethod.Get, $"incidents/{incidentId}", HttpStatusCode.OK);

        internal Task<IncidentDetailDto> CreateIncidentAsync(CreateIncidentRequest body) =>
            SendAsync<IncidentDetailDto>(HttpMethod.Post, "incidents", HttpStatusCode.Created, body);

        internal Task<ConfirmationResponseDto> ConfirmIncidentAsync(long incidentId) =>
            SendAsync<ConfirmationResponseDto>(HttpMethod.Post, $"incidents/{incidentId}/confirm", HttpStatusCode.OK);

        private async Task<T> SendAsync<T>(HttpMethod method, string path, HttpStatusCode expectedStatus,
            object payload = null) where T : class
        {
            if (baseAddress == null)
            {
                throw new AuthApiException("La dirección de la API no está configurada o no es válida.");
            }

            var token = auth.GetAccessToken();
            if (string.IsNullOrEmpty(token))
            {
                throw new AuthApiException("Tu sesión ha expirado. Vuelve a iniciar sesión.");
            }

            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            using (var request = new HttpRequestMessage(method, new Uri(baseAddress, path)))
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                if (payload != null)
                {
                    using (var buffer = new MemoryStream())
                    {
                        new DataContractJsonSerializer(payload.GetType()).WriteObject(buffer, payload);
                        request.Content = new ByteArrayContent(buffer.ToArray());
                    }
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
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
                    throw new AuthApiException("La API tardó demasiado en responder. Inténtalo de nuevo.");
                }
                catch (Exception exception) when (exception is HttpRequestException || exception is IOException)
                {
                    throw new AuthApiException("No se pudo conectar con la API. Revisa tu conexión e inténtalo de nuevo.");
                }
                catch (Exception exception) when (exception is SerializationException || exception is XmlException)
                {
                    throw new AuthApiException("La API devolvió una respuesta que no se pudo leer.");
                }
            }
        }

        private static string GetHttpError(HttpStatusCode status, string path)
        {
            switch (status)
            {
                case HttpStatusCode.BadRequest:
                case (HttpStatusCode)422:
                    return path == "incidents" ?
                        "Revisa el título (3-140 caracteres), ubicación (3-200) y descripción (5-1000)." :
                        "La API rechazó los datos de la solicitud.";
                case HttpStatusCode.Unauthorized:
                    return "La sesión no es válida. Vuelve a iniciar sesión.";
                case HttpStatusCode.Forbidden:
                    return "La API no permite realizar esta operación.";
                case HttpStatusCode.NotFound:
                    return "El recurso solicitado no existe o fue eliminado.";
                default:
                    return $"La API no pudo completar la solicitud (HTTP {(int)status}).";
            }
        }
    }
}
