using System;
using CP_SDK_BS.Game;
using CP_SDK_BS.Game.BeatMaps;
using CP_SDK_BS.UI.Data;
using CP_SDK.Misc;
using Newtonsoft.Json.Linq;

namespace BeatSaberPlus_ChatRequest.Models
{
    /// <summary>
    /// Song entry
    /// </summary>
    public class SongEntry : SongListItem
    {
        internal DateTime? RequestTime;
        internal string    RequesterName = "";
        internal string    Message       = "";

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// Serialize into a JObject
        /// </summary>
        /// <param name="p_SongEntry">Source</param>
        /// <returns></returns>
        internal static JObject Serialize(SongEntry p_SongEntry)
        {
            return new JObject
            {
                ["key"] = p_SongEntry.BeatSaver_Map?.id ?? p_SongEntry.GetLevelHash(),
                ["rqt"] =
                    p_SongEntry.RequestTime.HasValue
                        ? Time.ToUnixTime(p_SongEntry.RequestTime.Value)
                        : Time.UnixTimeNow(),
                ["rqn"] = p_SongEntry.RequesterName,
                ["npr"] = p_SongEntry.TitlePrefix,
                ["msg"] = p_SongEntry.Message
            };
        }

        /// <summary>
        /// Deserialize from JObject
        /// </summary>
        /// <param name="p_JObject">Source</param>
        /// <returns></returns>
        internal static SongEntry Deserialize(JObject p_JObject)
        {
            string l_Key       = p_JObject["key"]?.Value<string>() ?? "";
            long   l_Time      = p_JObject["rqt"]?.Value<long>()   ?? Time.UnixTimeNow();
            string l_Requester = p_JObject["rqn"]?.Value<string>() ?? "";
            string l_Prefix    = p_JObject["npr"]?.Value<string>() ?? "";
            string l_Message   = p_JObject["msg"]?.Value<string>() ?? "";

            if (l_Key == "" && p_JObject.ContainsKey("id"))
                l_Key = p_JObject["id"].Value<int>().ToString("x");

            if (l_Key == "")
                return null;

            return new SongEntry
            {
                BeatSaver_Map = BeatMapsClient.GetFromCacheByKey(l_Key) ?? MapDetail.PartialFromKey(l_Key),
                RequestTime   = Time.FromUnixTime(l_Time),
                RequesterName = l_Requester,
                TitlePrefix   = l_Prefix,
                Message       = l_Message
            };
        }

        ////////////////////////////////////////////////////////////////////////////
        ////////////////////////////////////////////////////////////////////////////

        /// <summary>
        /// On show
        /// </summary>
        public override void OnShow()
        {
            Tooltip = "<b>Requested by</b> " + TitlePrefix + (TitlePrefix.Length != 0 ? " " : "") + RequesterName;

            if (RequestTime.HasValue)
            {
                long l_Elapsed = Time.UnixTimeNow() - Time.ToUnixTime(RequestTime.Value);
                if (l_Elapsed < 60 * 60)
                    Tooltip += "\n<align=\"center\">" + Math.Max(1, l_Elapsed / 60) + " minute(s) ago</align>";
                else if (l_Elapsed < 60 * 60 * 24)
                    Tooltip += "\n<align=\"center\">" + Math.Max(1, l_Elapsed / (60 * 60)) + " hour(s) ago</align>";
                else
                    Tooltip += "\n<align=\"center\">" + Math.Max(1, l_Elapsed / (60 * 60 * 24)) + " day(s) ago</align>";
            }

            if (!string.IsNullOrEmpty(Message))
                Tooltip += "\n" + Message;

            base.OnShow();
        }
    }
}
