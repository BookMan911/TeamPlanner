using System.Collections.Concurrent;
using LibreTranslate.Net;
using LibreTranslate.Net.Enhanced.Constants;
using LibreTranslate.Net.Enhanced.Models;

namespace TeamPlanner.Core.Services;

public class LanguageService
{
    
    
    private static readonly  LibreTranslate.Net.Enhanced.LibreTranslate _libreTranslate =
        new("http://127.0.0.1:5000");

    private static readonly ConcurrentDictionary<LanguageCode, ConcurrentDictionary<string, string>> _dictionary = new();
    private Tuple<LanguageCode, ConcurrentDictionary<string, string>>? _selected_lang;

    public bool IsLangaugeSupported(string code)
    {
        return true;
    }

    public void Select(LanguageCode? lang)
    {
        if (lang is null)
        {
            _selected_lang = null;
            return;
        }

        Console.WriteLine($"{lang} Language Selected");
        var cache = _dictionary.GetOrAdd(lang, _ => new ConcurrentDictionary<string, string>());
        _selected_lang = new Tuple<LanguageCode, ConcurrentDictionary<string, string>>(lang, cache);
    }

    public async Task<string> TranslateAsync(string word)
    {
        var selected = _selected_lang;
        if (selected is null)
        {
           
            return word;
        }

      

        if (string.IsNullOrWhiteSpace(word))
            return word;

        if (selected.Item2.TryGetValue(word.ToLower(), out var cached))
        {
            
            return cached;
        }

        try
        {
            string translated = await _libreTranslate.TranslateAsync(new Translate()
            {
                ApiKey = "",
                Source = LanguageCode.English,
                Target = selected.Item1,   // LanguageCode, no implicit string conversion
                Text = word.ToLower()
            });

            
            selected.Item2[word.ToLower()] = translated;
            return translated;
        }
        catch (Exception ex)
        {
         
            return word;
        }
    }

    // Sync wrapper only if a caller truly cannot await
    public string Translate(string word) => TranslateAsync(word).GetAwaiter().GetResult();

    public Exception? LoadLanguages() => null;
}