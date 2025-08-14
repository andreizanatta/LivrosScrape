using HtmlAgilityPack;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Xml.Serialization;

public class InfoLivro
{
    public InfoLivro() { }
    public string Url { get; set; }
    public string Titulo { get; set; }
    public decimal Preco { get; set; }
    public int NumeroEstrelas { get; set; }
    public string Categoria { get; set; }
}

class Program
{
    static async Task Main(string[] args)
    {
        try
        {

            var baseUrl = "https://books.toscrape.com/";
            using var httpClient = new HttpClient();

            Console.Write("Digite um preço para filtrar ou pressione ENTER para ignorar: ");
            string filtroPrecoInput = Console.ReadLine()?.Trim();
            decimal? filtroPreco = null;
            if (decimal.TryParse(filtroPrecoInput, NumberStyles.Any, CultureInfo.CurrentCulture, out var precoDecimal))
                filtroPreco = precoDecimal;

            Console.Write("Digite o número de estrelas (1 a 5) ou pressione ENTER para ignorar: ");
            string filtroEstrelasInput = Console.ReadLine()?.Trim();
            int? filtroEstrelas = null;
            if (int.TryParse(filtroEstrelasInput, out var estrelasInt))
                filtroEstrelas = estrelasInt;

            var homeHtml = "";
            try
            {
                homeHtml = await httpClient.GetStringAsync(baseUrl);
            }
            catch (HttpRequestException ex)
            {
                throw new Exception($"Erro ao acessar {baseUrl}: {ex.Message}");
            }

            var homeDoc = new HtmlDocument();
            homeDoc.LoadHtml(homeHtml);

            var categorias = homeDoc.DocumentNode
                .SelectNodes("//div[@class='side_categories']//ul//ul/li/a")
                ?.Take(3)
                .Select(a => new
                {
                    Name = WebUtility.HtmlDecode(a.InnerText.Trim()),
                    Url = new Uri(new Uri(baseUrl), a.GetAttributeValue("href", "")).ToString()
                }).ToList();

            if (categorias == null || categorias.Count == 0)
                throw new Exception("Nenhuma categoria encontrada no site.");

            var todosLivros = new List<InfoLivro>();

            foreach (var categoria in categorias)
            {
                Console.WriteLine($"Processando categoria: {categoria.Name}");
                var urlPagina = categoria.Url;

                while (true)
                {
                    string pageHtml;
                    try
                    {
                        pageHtml = await httpClient.GetStringAsync(urlPagina);
                    }
                    catch (HttpRequestException ex)
                    {
                        Console.WriteLine($"Erro ao acessar {urlPagina}: {ex.Message}");
                        break;
                    }
                    var pageDoc = new HtmlDocument();
                    pageDoc.LoadHtml(pageHtml);

                    var books = pageDoc.DocumentNode.SelectNodes("//article[@class='product_pod']");

                    if (books != null)
                    {
                        foreach (var book in books)
                        {
                            try
                            {
                                var tituloNode = book.SelectSingleNode(".//h3/a");
                                var titulo = WebUtility.HtmlDecode(tituloNode?.GetAttributeValue("title", "").Trim());

                                var precoText = book.SelectSingleNode(".//p[@class='price_color']")?.InnerText.Replace("£", "").Trim();
                                decimal.TryParse(precoText, NumberStyles.Number, CultureInfo.InvariantCulture, out var preco);

                                var estrelasClasse = book.SelectSingleNode(".//p[contains(@class,'star-rating')]")?.GetAttributeValue("class", "");
                                var estrelasTexto = estrelasClasse?.Replace("star-rating", "").Trim();
                                int estrelasNumero = estrelasTexto switch
                                {
                                    "One" => 1,
                                    "Two" => 2,
                                    "Three" => 3,
                                    "Four" => 4,
                                    "Five" => 5,
                                    _ => 0
                                };

                                var urlRelativaLivro = book.SelectSingleNode(".//h3/a")?.GetAttributeValue("href", "");
                                var urlLivro = new Uri(new Uri(urlPagina), urlRelativaLivro).ToString();

                                todosLivros.Add(new InfoLivro
                                {
                                    Titulo = titulo,
                                    Preco = preco,
                                    NumeroEstrelas = estrelasNumero,
                                    Categoria = categoria.Name,
                                    Url = urlLivro
                                });
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Erro ao processar um livro: " + ex.Message);
                                continue;
                            }
                        }
                    }

                    var nextPageNode = pageDoc.DocumentNode.SelectSingleNode("//li[@class='next']/a");
                    if (nextPageNode != null)
                    {
                        var nextPageUrl = nextPageNode.GetAttributeValue("href", "");
                        urlPagina = new Uri(new Uri(urlPagina), nextPageUrl).ToString();
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // Aplicar filtros
            var livrosFiltrados = todosLivros.AsEnumerable();
            if (filtroPreco.HasValue)
                livrosFiltrados = livrosFiltrados.Where(b => b.Preco >= filtroPreco.Value);
            if (filtroEstrelas.HasValue)
                livrosFiltrados = livrosFiltrados.Where(b => b.NumeroEstrelas >= filtroEstrelas.Value);

            var resultList = livrosFiltrados.ToList();

            // Salvar JSON
            try
            {
                var jsonContent = JsonSerializer.Serialize(resultList, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText("books.json", jsonContent);
                Console.WriteLine("\nArquivo books.json gerado.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao salvar arquivo books.json: {ex.Message}");
            }

            // Salvar XML
            try
            {
                var xmlSerializer = new XmlSerializer(typeof(List<InfoLivro>));
                using (var writer = new StreamWriter("books.xml"))
                {
                    xmlSerializer.Serialize(writer, resultList);
                }
                Console.WriteLine("Arquivo books.xml gerado.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao salvar arquivo books.xml: {ex.Message}");
            }

            await EnviarLivrosParaAPI(resultList, "https://httpbin.org/post");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Erro geral: " + ex.Message);
        }
    }

    static async Task EnviarLivrosParaAPI(List<InfoLivro> livros, string url)
    {
        try
        {
            var jsonContent = JsonSerializer.Serialize(livros, new JsonSerializerOptions { WriteIndented = true });

            using var client = new HttpClient();
            var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

            const int maxTentativas = 3;
            for (int tentativa = 1; tentativa <= maxTentativas; tentativa++)
            {
                try
                {
                    Console.WriteLine($"Tentativa {tentativa} de envio para {url}...");
                    var response = await client.PostAsync(url, content);

                    Console.WriteLine($"Status da requisição: {(int)response.StatusCode} - {response.ReasonPhrase}");

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();
                        Console.WriteLine("\nDados enviados com sucesso!");

                        Console.WriteLine($"\nResumo do envio:");
                        Console.WriteLine($"   Total de livros enviados: {livros.Count}");
                        foreach (var livro in livros)
                            Console.WriteLine($"   - {livro.Titulo} | {livro.Preco} | {livro.NumeroEstrelas} estrelas | {livro.Categoria}\n");

                        return;
                    }
                    else
                        Console.WriteLine($"Erro {response.StatusCode} ao enviar dados.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erro na tentativa {tentativa}: {ex.Message}");
                }

                await Task.Delay(2000);
            }
            Console.WriteLine("\nNão foi possível enviar os dados após várias tentativas.");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Erro ao enviar dados: " + ex.Message);
        }
    }
}