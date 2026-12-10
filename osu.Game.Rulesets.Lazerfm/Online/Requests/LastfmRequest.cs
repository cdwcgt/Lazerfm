using System.Collections.Generic;
using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;
using osu.Game.Online.API;
using osu.Game.Rulesets.Lazerfm.Online.Requests.Responses;

namespace osu.Game.Rulesets.Lazerfm.Online.Requests
{
    public abstract class LastfmRequest<T> : OsuJsonWebRequest<T>
    {
        public abstract string MethodName { get; }
        protected string BaseUrl => "https://ws.audioscrobbler.com/2.0/";

        public virtual bool RequiresSignature => true;

        public virtual bool RequiresSession => true;

        public readonly Dictionary<string, string> Parameters = new();

        public ResponseError? Error;

        protected LastfmRequest()
        {
            Url = $"{BaseUrl}";
            Parameters.Add("method", MethodName);

            Failed += _ => readApiError();
            Finished += readApiError;
        }

        private void readApiError()
        {
            string? response = GetResponseString();
            if (string.IsNullOrEmpty(response))
                return;

            try
            {
                // A Last.fm API error can be returned with an HTTP success status.
                var error = JsonConvert.DeserializeObject<ResponseError>(response);
                if (error != null && (int)error.Error != 0)
                    Error = error;
            }
            catch (JsonException)
            {
                // A proxy or transient failure may return a non-JSON response.
            }
        }

        protected override void PrePerform()
        {
            base.PrePerform();

            if (Method == HttpMethod.Get)
            {
                foreach (var param in Parameters)
                {
                    AddParameter(param.Key, param.Value, RequestParameterType.Query);
                }

                AddParameter("format", "json");
                return;
            }

            var formData = new FormUrlEncodedContent(Parameters);
            AddRaw(formData.ReadAsStream());
        }
    }
}
