using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace synapic.net.Core.ML
{
    public class BasicTokenizer
    {
        private readonly Dictionary<string, int> _vocab;
        private readonly Dictionary<int, string> _idsToTokens;
        
        public BasicTokenizer(string vocabPath)
        {
            _vocab = new Dictionary<string, int>();
            _idsToTokens = new Dictionary<int, string>();
            
            if (File.Exists(vocabPath))
            {
                var lines = File.ReadAllLines(vocabPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string token = lines[i];
                    _vocab[token] = i;
                    _idsToTokens[i] = token;
                }
            }
        }

        public string Decode(List<long> tokenIds)
        {
            var tokens = new List<string>();
            foreach (var id in tokenIds)
            {
                int i = (int)id;
                if (_idsToTokens.ContainsKey(i))
                {
                    string token = _idsToTokens[i];
                    
                    // Filter special tokens
                    if (token == "[PAD]" || token == "[UNK]" || token == "[CLS]" || token == "[SEP]" || token == "[MASK]")
                        continue;
                        
                    // Remove "##" for subwords (BERT style)
                    if (token.StartsWith("##"))
                    {
                        token = token.Substring(2);
                        // attach to previous if possible
                        if (tokens.Count > 0)
                        {
                            tokens[tokens.Count - 1] += token;
                            continue;
                        }
                    }
                    
                    tokens.Add(token);
                }
            }
            return string.Join(" ", tokens).Trim();
        }
        
        // Encode not strictly needed for generation unless we prompt it, 
        // but good to have signature.
        public List<long> Encode(string text)
        {
            throw new NotImplementedException("Encoding not implemented yet.");
        }
    }
}
