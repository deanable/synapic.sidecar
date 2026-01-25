using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace synapic.net.Infrastructure.Inference
{
    /// <summary>
    /// A simple BERT-style tokenizer for decoding model outputs.
    /// Handles basic vocabulary loading and subword reconstruction (##).
    /// </summary>
    public class SimpleTokenizer
    {
        private readonly Dictionary<int, string> _vocab;
        
        // Common special tokens for BERT-like models
        public const int PAD_TOKEN_ID = 0;
        public const int UNK_TOKEN_ID = 100;
        public const int CLS_TOKEN_ID = 101;
        public const int SEP_TOKEN_ID = 102;
        public const int MASK_TOKEN_ID = 103;

        public SimpleTokenizer(string vocabPath)
        {
            _vocab = new Dictionary<int, string>();
            
            if (File.Exists(vocabPath))
            {
                var lines = File.ReadAllLines(vocabPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    _vocab[i] = lines[i];
                }
            }
        }

        /// <summary>
        /// Decodes a list of token IDs into a string.
        /// </summary>
        public string Decode(List<int> ids, bool skipSpecialTokens = true)
        {
            var sb = new StringBuilder();
            
            foreach (var id in ids)
            {
                if (_vocab.TryGetValue(id, out var token))
                {
                    // Skip special tokens if requested
                    if (skipSpecialTokens && token.StartsWith("[") && token.EndsWith("]"))
                        continue;

                    // Handle subword tokens (e.g., "##ing")
                    if (token.StartsWith("##"))
                    {
                        sb.Append(token.Substring(2));
                    }
                    else
                    {
                        // Add space before new words (unless it's the start)
                        if (sb.Length > 0) 
                            sb.Append(" ");
                        
                        sb.Append(token);
                    }
                }
            }
            
            return sb.ToString().Trim();
        }
    }
}
