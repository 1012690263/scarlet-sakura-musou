using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Yukine.SpineRuntime
{
    /// <summary>
    /// Fast, zero-dependency pure C# JSON parser for Unity (parses Spine 3.8.75 skeleton JSON).
    /// </summary>
    public static class MiniJson
    {
        public static object Deserialize(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            using (var parser = new Parser(json))
            {
                return parser.ParseValue();
            }
        }

        private sealed class Parser : IDisposable
        {
            private const string WordBreak = "{}[],:\"";
            private StringReader _json;

            public Parser(string jsonString)
            {
                _json = new StringReader(jsonString);
            }

            public void Dispose()
            {
                _json?.Dispose();
                _json = null;
            }

            private enum Token { None, CurlyOpen, CurlyClose, SquaredOpen, SquaredClose, Colon, Comma, String, Number, True, False, Null }

            private void EatWhitespace()
            {
                while (_json.Peek() != -1 && char.IsWhiteSpace((char)_json.Peek()))
                    _json.Read();
            }

            private char PeekChar => _json.Peek() == -1 ? '\0' : (char)_json.Peek();
            private char NextChar => _json.Read() == -1 ? '\0' : (char)0;

            private string NextWord()
            {
                var sb = new StringBuilder();
                while (_json.Peek() != -1)
                {
                    char c = (char)_json.Peek();
                    if (char.IsWhiteSpace(c) || WordBreak.IndexOf(c) != -1) break;
                    sb.Append((char)_json.Read());
                }
                return sb.ToString();
            }

            private Token NextToken()
            {
                EatWhitespace();
                if (_json.Peek() == -1) return Token.None;
                char c = (char)_json.Peek();
                switch (c)
                {
                    case '{': return Token.CurlyOpen;
                    case '}': _json.Read(); return Token.CurlyClose;
                    case '[': return Token.SquaredOpen;
                    case ']': _json.Read(); return Token.SquaredClose;
                    case ',': _json.Read(); return Token.Comma;
                    case '"': return Token.String;
                    case ':': return Token.Colon;
                    case '0': case '1': case '2': case '3': case '4':
                    case '5': case '6': case '7': case '8': case '9':
                    case '-': return Token.Number;
                }
                string word = NextWord();
                switch (word)
                {
                    case "false": return Token.False;
                    case "true": return Token.True;
                    case "null": return Token.Null;
                }
                return Token.None;
            }

            public object ParseValue()
            {
                return ParseByToken(NextToken());
            }

            private object ParseByToken(Token tok)
            {
                switch (tok)
                {
                    case Token.String: return ParseString();
                    case Token.Number: return ParseNumber();
                    case Token.CurlyOpen: return ParseObject();
                    case Token.SquaredOpen: return ParseArray();
                    case Token.True: return true;
                    case Token.False: return false;
                    case Token.Null: return null;
                    default: return null;
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                var table = new Dictionary<string, object>();
                _json.Read(); // '{'
                while (true)
                {
                    switch (NextToken())
                    {
                        case Token.None: return null;
                        case Token.Comma: continue;
                        case Token.CurlyClose: return table;
                        default:
                            string name = ParseString();
                            if (name == null) return null;
                            if (NextToken() != Token.Colon) return null;
                            _json.Read(); // ':'
                            table[name] = ParseValue();
                            break;
                    }
                }
            }

            private List<object> ParseArray()
            {
                var array = new List<object>();
                _json.Read(); // '['
                while (true)
                {
                    Token tok = NextToken();
                    switch (tok)
                    {
                        case Token.None: return null;
                        case Token.Comma: continue;
                        case Token.SquaredClose: return array;
                        default:
                            array.Add(ParseByToken(tok));
                            break;
                    }
                }
            }

            private string ParseString()
            {
                var sb = new StringBuilder();
                _json.Read(); // opening '"'
                while (_json.Peek() != -1)
                {
                    char c = (char)_json.Read();
                    if (c == '"') break;
                    if (c == '\\')
                    {
                        if (_json.Peek() == -1) break;
                        char esc = (char)_json.Read();
                        switch (esc)
                        {
                            case '"': case '\\': case '/': sb.Append(esc); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                var hex = new char[4];
                                for (int i = 0; i < 4; i++) hex[i] = (char)_json.Read();
                                sb.Append((char)Convert.ToInt32(new string(hex), 16));
                                break;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private object ParseNumber()
            {
                string number = NextWord();
                if (number.IndexOf('.') == -1 && number.IndexOf('e') == -1 && number.IndexOf('E') == -1)
                {
                    if (long.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lv))
                        return lv;
                }
                if (double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double dv))
                    return dv;
                return 0.0;
            }
        }
    }
}
