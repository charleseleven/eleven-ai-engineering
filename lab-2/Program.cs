// Lab 2 — Token Lab
// Compara quantos tokens o mesmo conteúdo custa em português × inglês
// usando o tokenizer do gpt-4o (vocabulário o200k_base).

using Microsoft.ML.Tokenizers;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o"); // vocabulário o200k_base

// ---------------------------------------------------------------------------
// Parte 1 — exemplo do enunciado
// ---------------------------------------------------------------------------
string pt = "A implementação da solução de atendimento automatizado reduziu significativamente o tempo de resposta.";
string en = "The implementation of the automated support solution significantly reduced response time.";

Console.WriteLine("=== Exemplo do enunciado ===");
foreach (var (label, text) in new[] { ("PT", pt), ("EN", en) })
{
    var tokens = tokenizer.EncodeToTokens(text, out _);
    Console.WriteLine($"{label}: {tokens.Count} tokens | {text.Split(' ').Length} palavras");
    Console.WriteLine("    " + string.Join(" | ", tokens.Select(t => $"[{t.Value}]")));
}

// Estimativa de custo (preços fictícios: carregue os reais do SQL Server no projeto)
decimal precoEntradaPorMilhao = 0.40m;
int n = tokenizer.CountTokens(pt);
Console.WriteLine($"Custo de 1 milhão de mensagens como essa: US$ {n * precoEntradaPorMilhao:F2}");

// ---------------------------------------------------------------------------
// Parte 2 — Tarefas: 5 tipos de texto, PT × EN, razão tokens/palavra
// ---------------------------------------------------------------------------
var casos = new (string Tipo, string Pt, string En)[]
{
    ("Conversa",
     "Oi! Tudo bem? Você consegue me ajudar a remarcar a reunião de amanhã para depois do almoço?",
     "Hi! How are you? Can you help me reschedule tomorrow's meeting to after lunch?"),

    ("Jurídico",
     "O contratante obriga-se a efetuar o pagamento no prazo de trinta dias, sob pena de multa moratória de dois por cento e juros de um por cento ao mês.",
     "The contracting party undertakes to make payment within thirty days, subject to a late penalty of two percent and interest of one percent per month."),

    ("Código C#",
     """
     // Calcula o desconto do cliente com base no histórico de compras
     public decimal CalcularDesconto(Cliente cliente, decimal valorPedido)
     {
         var totalComprado = cliente.Pedidos.Sum(p => p.ValorTotal);
         return totalComprado > 10000 ? valorPedido * 0.1m : 0m;
     }
     """,
     """
     // Calculates the customer discount based on purchase history
     public decimal CalculateDiscount(Customer customer, decimal orderAmount)
     {
         var totalPurchased = customer.Orders.Sum(o => o.TotalAmount);
         return totalPurchased > 10000 ? orderAmount * 0.1m : 0m;
     }
     """),

    ("JSON",
     """{"cliente": {"nome": "Maria Souza", "endereco": {"cidade": "Recife", "estado": "PE"}, "pedidos": [{"numero": 1042, "situacao": "entregue", "valorTotal": 349.90}]}}""",
     """{"customer": {"name": "Maria Souza", "address": {"city": "Recife", "state": "PE"}, "orders": [{"number": 1042, "status": "delivered", "totalAmount": 349.90}]}}"""),

    ("Emojis",
     "Adorei o atendimento! 😍🚀 Chegou super rápido 📦✅ e o suporte foi incrível 🙌👏 Recomendo demais! ⭐⭐⭐⭐⭐",
     "Loved the service! 😍🚀 It arrived super fast 📦✅ and the support was amazing 🙌👏 Highly recommend! ⭐⭐⭐⭐⭐"),
};

// Palavras = trechos separados por espaço em branco (espaço, tab, quebra de linha).
// O enunciado usa Split(' '), que conta errado em texto com várias linhas ou indentação (código).
static int ContarPalavras(string texto) =>
    texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

Console.WriteLine("\n=== Tarefas: PT × EN (o200k_base) ===\n");
Console.WriteLine("| Tipo | Tokens PT | Palavras PT | Tokens/palavra PT | Tokens EN | Palavras EN | Tokens/palavra EN | PT/EN (tokens) |");
Console.WriteLine("|---|---:|---:|---:|---:|---:|---:|---:|");

int somaPt = 0, somaEn = 0;
foreach (var (tipo, textoPt, textoEn) in casos)
{
    int tPt = tokenizer.CountTokens(textoPt), wPt = ContarPalavras(textoPt);
    int tEn = tokenizer.CountTokens(textoEn), wEn = ContarPalavras(textoEn);
    somaPt += tPt;
    somaEn += tEn;

    Console.WriteLine(
        $"| {tipo} | {tPt} | {wPt} | {(double)tPt / wPt:F2} | {tEn} | {wEn} | {(double)tEn / wEn:F2} | {(double)tPt / tEn:F2}x |");
}

Console.WriteLine($"\nTotal: PT {somaPt} tokens × EN {somaEn} tokens → PT custa {(double)somaPt / somaEn:F2}x o EN");

// Custo de 1 milhão de mensagens de cada tipo (mesmo preço fictício)
Console.WriteLine("\n=== Custo de 1 milhão de mensagens (US$ 0,40 / 1M tokens de entrada, fictício) ===\n");
Console.WriteLine("| Tipo | PT (US$) | EN (US$) |");
Console.WriteLine("|---|---:|---:|");
foreach (var (tipo, textoPt, textoEn) in casos)
{
    decimal custoPt = tokenizer.CountTokens(textoPt) * precoEntradaPorMilhao;
    decimal custoEn = tokenizer.CountTokens(textoEn) * precoEntradaPorMilhao;
    Console.WriteLine($"| {tipo} | {custoPt:F2} | {custoEn:F2} |");
}

// Como os emojis viram tokens (bytes UTF-8 agrupados pelo BPE).
// Quando um emoji é quebrado em vários tokens de bytes, o Value de cada pedaço mostra o
// caractere inteiro; por isso imprimimos também o Id: IDs diferentes = tokens diferentes.
Console.WriteLine("\n=== Tokens do caso Emojis (PT): [texto#id] ===");
var tokensEmoji = tokenizer.EncodeToTokens(casos[^1].Pt, out _);
Console.WriteLine(string.Join(" | ", tokensEmoji.Select(t => $"[{t.Value}#{t.Id}]")));
