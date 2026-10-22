using SharpMind.Inference.Chat.PromptFormatters;
using SharpMind.Model;
using SharpMind.Model.Format;
using SharpMind.Tokenization;

namespace PathOfTheInfiniteCore
{
    public sealed class ModelData(Transformer transformer, TransformerWeights weights, ModelMetaData meta, Tokenizer tokenizer, IChatPromptFormatter formatter) : IDisposable
    {
        public Transformer Transformer { get; init; } = transformer;
        public TransformerWeights Weights { get; init; } = weights;
        public ModelMetaData Meta { get; init; } = meta;
        public Tokenizer Tokenizer { get; init; } = tokenizer;
        public IChatPromptFormatter Formatter { get; init; } = formatter;
        public void Dispose()
        {
            Transformer.Dispose();
            Weights.Dispose();
        }
    }
}
