using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace LandingPage.Models
{
    // Step 25.10: one Steam news item: title, date, link, the article's HTML and its cover image (the RSS enclosure, the
    // big picture on the Steam News Hub), else the first picture in the article.
    public sealed class SteamNewsItem
    {
        public string Title { get; set; }
        public string Link { get; set; }
        public DateTime? Date { get; set; }
        public string Html { get; set; }
        public string Cover { get; set; }
        public string Author { get; set; }
        public string Summary(int length)
        {
            var text = Regex.Replace(Html ?? string.Empty,@"<(br|/p|/div|/li|/h\d)[^>]*>","\n",RegexOptions.IgnoreCase);
            text = WebUtility.HtmlDecode(Regex.Replace(text,"<[^>]+>",string.Empty));
            text = Regex.Replace(text,@"[ \t ]+"," "); text = Regex.Replace(text,@"\s*\n\s*(\n\s*)+","\n\n").Trim();
            return length > 0 && text.Length > length ? text.Substring(0,Math.Max(0,length)).TrimEnd() + "…" : text;
        }

        // Owner report (text drawn over itself in "the whole article"): Steam's YouTube embeds carry an iframe with
        // style="position:absolute;...", and Playnite's HTML renderer then lays the rest of the article on top of itself.
        // The article is shown with each YouTube embed as its thumbnail linking to the video, without iframes, scripts,
        // click handlers or positioning styles.
        public string ArticleHtml => CleanArticle(Html);

        // <div class="bb_table|bb_table_tr|bb_table_td|bb_table_th"> ... </div> -> table, tr, td, th (closing tags matched by depth).
        private static string SteamTables(string html)
        {
            if (html.IndexOf("bb_table",StringComparison.OrdinalIgnoreCase) < 0) return html;
            var open = new Stack<string>();
            return Regex.Replace(html,"<div\\b([^>]*)>|</div\\s*>",match =>
            {
                if (match.Value.StartsWith("</",StringComparison.Ordinal)) return open.Count > 0 ? "</" + open.Pop() + ">" : match.Value;
                var css = Regex.Match(match.Groups[1].Value,"class\\s*=\\s*\"([^\"]*)\"",RegexOptions.IgnoreCase).Groups[1].Value.Split(' ');
                string tag = "div", start = match.Value;
                if (css.Contains("bb_table")) { tag = "table"; start = "<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\" style=\"border-collapse:collapse;width:100%\">"; }
                else if (css.Contains("bb_table_tr")) { tag = "tr"; start = "<tr>"; }
                else if (css.Contains("bb_table_th")) { tag = "th"; start = "<th style=\"vertical-align:top\">"; }
                else if (css.Contains("bb_table_td")) { tag = "td"; start = "<td style=\"vertical-align:top\">"; }
                open.Push(tag);
                return start;
            },RegexOptions.IgnoreCase);
        }

        public static string CleanArticle(string html)
        {
            if (string.IsNullOrEmpty(html)) return html ?? string.Empty;
            var options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
            html = Regex.Replace(html,"<div[^>]*data-youtube=\"([^\"]+)\"[^>]*>.*?</div>",
                match => "<p><a href=\"https://www.youtube.com/watch?v=" + match.Groups[1].Value + "\"><img src=\"https://img.youtube.com/vi/" + match.Groups[1].Value + "/hqdefault.jpg\"></a><br><a href=\"https://www.youtube.com/watch?v=" + match.Groups[1].Value + "\">\u25B6 Watch on YouTube</a></p>",options);
            html = Regex.Replace(html,"<iframe\\b.*?(</iframe>|/>)",string.Empty,options);
            html = Regex.Replace(html,"<script\\b.*?</script>",string.Empty,options);
            html = Regex.Replace(html,"\\s(on\\w+)\\s*=\\s*(\"[^\"]*\"|'[^']*')",string.Empty,options);
            // Steam writes tables as <div class="bb_table"> rows and cells with stray <colgroup>/<col> tags inside a div; without
            // Steam's style sheet the renderer took the cols for table columns of a normal block and drew the text over itself.
            // They become real tables, and the stray column tags go.
            html = Regex.Replace(html,"</?colgroup\\b[^>]*>|<col\\b[^>]*/?>",string.Empty,options);
            html = SteamTables(html);
            // Positioning styles (absolute, fixed, floats, top/left...) are dropped; the rest of a style stays.
            html = Regex.Replace(html,"\\sstyle\\s*=\\s*\"([^\"]*)\"",match =>
            {
                var kept = string.Join(";",match.Groups[1].Value.Split(';').Where(rule => !Regex.IsMatch(rule,"^\\s*(position|top|left|right|bottom|float|z-index)\\s*:",RegexOptions.IgnoreCase)));
                return string.IsNullOrWhiteSpace(kept) ? string.Empty : " style=\"" + kept + "\"";
            },options);
            return html;
        }
    }

    // Step 25.10: Steam news of a game, from the same store RSS feed Steam News and Players Viewer reads
    // (store.steampowered.com/feeds/news/app/<id>/l=<language>), kept for 30 minutes.
    public static class SteamNews
    {
        private sealed class Entry { public DateTime At; public List<SteamNewsItem> Items; }
        private static readonly ConcurrentDictionary<string,Entry> cache = new ConcurrentDictionary<string,Entry>();
        private static HttpClient client;
        // Test hook: returns the feed text for an address (null when it fails).
        public static Func<string,Task<string>> Download = DownloadAsync;
        public static TimeSpan CacheTime = TimeSpan.FromMinutes(30);

        public static async Task<List<SteamNewsItem>> GetAsync(string steamId,string language)
        {
            if (string.IsNullOrEmpty(steamId)) return new List<SteamNewsItem>();
            language = string.IsNullOrWhiteSpace(language) ? "english" : language.Trim().ToLowerInvariant();
            var key = steamId + "|" + language;
            if (cache.TryGetValue(key,out var entry) && DateTime.UtcNow - entry.At < CacheTime) return entry.Items;
            string text = null;
            try { text = await Download("https://store.steampowered.com/feeds/news/app/" + Uri.EscapeDataString(steamId) + "/l=" + Uri.EscapeDataString(language)).ConfigureAwait(false); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Steam news could not be downloaded."); }
            var items = Parse(text);
            if (text != null)
            {
                foreach (var old in cache.Where(item => DateTime.UtcNow - item.Value.At >= CacheTime).Select(item => item.Key).ToList()) cache.TryRemove(old,out _);
                if (cache.Count >= 50) cache.Clear();
            }
            if (text != null) cache[key] = new Entry { At = DateTime.UtcNow, Items = items };
            return items;
        }

        public static void Clear() => cache.Clear();

        public static List<SteamNewsItem> Parse(string rss)
        {
            var list = new List<SteamNewsItem>();
            if (string.IsNullOrWhiteSpace(rss)) return list;
            try
            {
                var document = XDocument.Parse(rss);
                foreach (var item in document.Descendants("item"))
                {
                    var html = (string)item.Element("description") ?? string.Empty;
                    var cover = (string)item.Elements("enclosure").FirstOrDefault(e => ((string)e.Attribute("type") ?? "image").StartsWith("image",StringComparison.OrdinalIgnoreCase))?.Attribute("url");
                    if (string.IsNullOrEmpty(cover)) cover = Regex.Match(html,"<img[^>]+src=\"([^\"]+)\"",RegexOptions.IgnoreCase).Groups[1].Value;
                    DateTimeOffset date; // "Fri, 11 Dec 2026 08:09:35 +0000"
                    var dated = DateTimeOffset.TryParse((string)item.Element("pubDate") ?? string.Empty,CultureInfo.InvariantCulture,DateTimeStyles.AllowWhiteSpaces,out date);
                    list.Add(new SteamNewsItem
                    {
                        Title = WebUtility.HtmlDecode((string)item.Element("title") ?? string.Empty).Trim(),
                        Link = ((string)item.Element("link") ?? string.Empty).Trim(),
                        Author = ((string)item.Element("author") ?? string.Empty).Trim(),
                        Html = html, Cover = string.IsNullOrEmpty(cover) ? null : cover, Date = dated ? date.LocalDateTime : (DateTime?)null,
                    });
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Steam news feed could not be read."); }
            return list;
        }

        private static async Task<string> DownloadAsync(string address)
        {
            if (client == null)
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch (Exception) { }
                client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) StartPage-Enhanced/" + typeof(SteamNews).Assembly.GetName().Version.ToString(3));
            }
            using (var response = await client.GetAsync(address).ConfigureAwait(false))
                return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync().ConfigureAwait(false) : null;
        }
    }
}
