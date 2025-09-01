using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PdlTools
{
    public sealed class PdlProcessorOptions
    {
        public bool CollapseBlankLines { get; set; } = true;
        public string SendOutputFn { get; set; } = "envia";
        public string WaitInputFn { get; set; } = "espera";
        public string ReleaseZoneFn { get; set; } = "release_zone";
    }

    public sealed class PdlProcessor
    {
        // ═══════════════ regex básicos ═══════════════
        static readonly Regex BeginRegex = new(@"^\s*BEGIN\b", RegexOptions.IgnoreCase);
        static readonly Regex SelectStart = new(@"^\s*SELECT\s+back_HOME_opt", RegexOptions.IgnoreCase);
        static readonly Regex EndSelect = new(@"^\s*ENDSELECT\b", RegexOptions.IgnoreCase);

        static readonly Regex MoveHead = new(
            @"^(?<indent>\s*)(?<verb>MOVE(?:FLY)?)\s+(?<type>JOINT|LINEAR)\s+TO\s+(?<target>[^\r\n,]+?)(?<adv>\s+ADVANCE)?\s*(?<comma>,)?\s*$",
            RegexOptions.IgnoreCase);

        static readonly Regex WithCond = new(@"^\s*WITH\s+CONDITION\[(?<c>.+?)\],?\s*$", RegexOptions.IgnoreCase);
        static readonly Regex WithMotion = new(@"^\s*WITH\s+\$[A-Z0-9_]+\s*=\s*[^,]+,\s*$", RegexOptions.IgnoreCase);
        static readonly Regex EndMove = new(@"^\s*ENDMOVE\s*$", RegexOptions.IgnoreCase);
        static readonly Regex SpotRegex = new(@"\bspot\s*\(", RegexOptions.IgnoreCase);

        // set_fly  →  ações externas
        static readonly Regex FlyRel = new(@"set_fly\s*\(\s*rel_zone_fly\s*\(\s*(?<zone>\d+)\s*,\s*'(?<id>[^']+)'\s*\)\s*,\s*(?<st>ON|OFF|TRUE|FALSE)\s*\)", RegexOptions.IgnoreCase);
        static readonly Regex FlyOut = new(@"set_fly\s*\(\s*(?<sig>O\d+)\s*,\s*(?<st>ON|OFF|TRUE|FALSE)\s*\)", RegexOptions.IgnoreCase);
        static readonly Regex FlyIn = new(@"set_fly\s*\(\s*(?<sig>I\d+)\s*,\s*(?<st>ON|OFF|TRUE|FALSE)\s*\)", RegexOptions.IgnoreCase);

        readonly PdlProcessorOptions _opt;
        public PdlProcessor(PdlProcessorOptions? o = null) => _opt = o ?? new();

        // compatível com a UI
        public static string ProcessFile(string path, string? _ = null, PdlProcessorOptions? opt = null) =>
            new PdlProcessor(opt).Process(File.ReadAllText(path));

        // ═══════════════ processamento principal ═══════════════
        public string Process(string text)
        {
            var src = Split(text);
            var dest = new List<string>(src.Count);

            bool insideProgram = false;
            for (int i = 0; i < src.Count;)
            {
                var line = src[i];

                if (!insideProgram)
                {
                    dest.Add(line);
                    if (BeginRegex.IsMatch(line)) insideProgram = true;
                    i++;
                    continue;
                }

                // regra 1 – SELECT back_HOME_opt
                if (SelectStart.IsMatch(line))
                {
                    do { dest.Add(Comment(line)); i++; line = i < src.Count ? src[i] : null; }
                    while (line is not null && !EndSelect.IsMatch(line));
                    if (line is not null) { dest.Add(Comment(line)); i++; }
                    continue;
                }

                // bloco MOVE
                var mh = MoveHead.Match(line);
                if (mh.Success)
                {
                    i = HandleMove(src, i, mh, dest);
                    continue;
                }

                dest.Add(line);
                i++;
            }

            var final = _opt.CollapseBlankLines ? Collapse(dest) : dest;
            return string.Concat(final);
        }

        // ═══════════════ MOVE handler ═══════════════
        int HandleMove(IReadOnlyList<string> src, int start, Match head, List<string> dest)
        {
            var block = new List<string> { src[start] };
            int i = start + 1;
            bool hasEnd = false;

            while (i < src.Count)
            {
                if (EndMove.IsMatch(src[i])) { hasEnd = true; block.Add(src[i++]); break; }
                if (MoveHead.IsMatch(src[i])) break;
                block.Add(src[i++]);
            }

            dest.AddRange(TransformMove(block, head, hasEnd));
            return i;
        }

        List<string> TransformMove(List<string> block, Match head, bool hasEnd)
        {
            string indent = head.Groups["indent"].Value;
            string target = head.Groups["target"].Value.Trim();
            bool isSpot = target.StartsWith("WP_", StringComparison.OrdinalIgnoreCase);

            var keepSpot = new List<string>();
            var commentList = new List<string>();
            var actions = new List<string>();

            foreach (var l in block.Skip(1).Where(x => !EndMove.IsMatch(x)))
            {
                if (WithCond.IsMatch(l))
                {
                    string cond = WithCond.Match(l).Groups["c"].Value.Trim();

                    if (SpotRegex.IsMatch(cond)) { keepSpot.Add(l); continue; }

                    var conv = ConvertCond(cond, indent);
                    if (conv.Any()) { commentList.Add(Comment(l)); actions.AddRange(conv); }
                    else commentList.Add(Comment(l));
                    continue;
                }

                if (WithMotion.IsMatch(l)) { commentList.Add(Comment(l)); continue; }

                commentList.Add(l);
            }

            var res = new List<string>();

            if (isSpot)                                   // ponto de solda
            {
                res.Add(block[0]);
                res.AddRange(keepSpot);
                res.AddRange(commentList);
                if (hasEnd) res.Add("ENDMOVE" + NL());
                res.AddRange(actions);
            }
            else                                          // movimentação comum
            {
                string clean = Regex.Replace(block[0], @"\s+ADVANCE\b", "", RegexOptions.IgnoreCase);
                clean = Regex.Replace(clean, @",\s*$", "", RegexOptions.IgnoreCase);
                res.Add(clean);
                res.AddRange(commentList);
                if (hasEnd) res.Add(Comment("ENDMOVE" + NL()));
                res.AddRange(actions);
            }

            return res;
        }

        List<string> ConvertCond(string cond, string indent)
        {
            var list = new List<string>();

            var rel = FlyRel.Match(cond);
            if (rel.Success)
            {
                list.Add($"{indent}{_opt.ReleaseZoneFn}({rel.Groups["zone"].Value}, '{rel.Groups["id"].Value}'){NL()}");
                return list;
            }

            var outp = FlyOut.Match(cond);
            if (outp.Success)
            {
                list.Add($"{indent}{_opt.SendOutputFn}({outp.Groups["sig"].Value}, {outp.Groups["st"].Value.ToUpperInvariant()}){NL()}");
                return list;
            }

            var inp = FlyIn.Match(cond);
            if (inp.Success)
            {
                list.Add($"{indent}{_opt.WaitInputFn}({inp.Groups["sig"].Value}, {inp.Groups["st"].Value.ToUpperInvariant()}){NL()}");
                return list;
            }
            return list;
        }

        // ═══════════════ utilidades ═══════════════
        static string NL() => Environment.NewLine;

        static List<string> Split(string t)
        {
            var l = new List<string>();
            using var sr = new StringReader(t);
            string s;
            while ((s = sr.ReadLine()) != null) l.Add(s + NL());
            return l;
        }

        static string Comment(string line) => Regex.Replace(line, @"^(\s*)", "$1-- ");

        static List<string> Collapse(List<string> lines)
        {
            var r = new List<string>(lines.Count);
            bool blank = false;
            foreach (var l in lines)
            {
                bool cur = string.IsNullOrWhiteSpace(l);
                if (cur && blank) continue;
                r.Add(l);
                blank = cur;
            }
            return r;
        }
    }
}