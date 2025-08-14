DesafioTecnico-Unecont – Scraper em .NET

Aplicativo de console em .NET que faz scraping do site de testes books.toscrape.com.

Funcionalidades:
Varre todas as páginas das 3 primeiras categorias.
Coleta: Título, Preço, Número de estrelas, Categoria, URL do livro.
Permite filtrar por preço e número de estrelas (1–5).
Gera arquivos books.json (JSON indentado) e books.xml (estrutura equivalente).
Envia o conteúdo filtrado via POST para https://httpbin.org/post.

Pré-requisitos
.NET SDK 8.0

Internet liberada para acessar https://books.toscrape.com/ e https://httpbin.org/post.

Como baixar o projeto
git clone https://github.com/andreizanatta/LivrosScrape.git

Dependências
O projeto usa:
HtmlAgilityPack (parsing de HTML)

Como executar
dotnet run

Durante a execução, o app fará duas perguntas no console:
Preço para filtrar
Ex.: 51,77

Pressione ENTER para ignorar.

Número de estrelas (1 a 5)
Pressione ENTER para ignorar.

Exemplo de interação:
Digite o preço exato para filtrar (ex: 51.77) ou pressione ENTER para ignorar: 45,17
Digite o número de estrelas (1 a 5) ou pressione ENTER para ignorar: 4

Saída e arquivos gerados

Ao finalizar, o app:
Mostra no console o total de itens após filtros.
Salva arquivos na pasta atual, bin\Debug\net8.0
books.json e books.xml

Tenta enviar o JSON filtrado via POST para https://httpbin.org/post e exibe o status da requisição.

Exemplo de json:
{
  "Url": "https://books.toscrape.com/catalogue/its-only-the-himalayas_981/index.html",
  "Titulo": "It's Only the Himalayas",
  "Preco": 45.17,
  "NumeroEstrelas": 2,
  "Categoria": "Travel"
}

Exemplo XML:
<ArrayOfBookInfo>
  <BookInfo>
    <Url>https://books.toscrape.com/catalogue/its-only-the-himalayas_981/index.html</Url>
    <Titulo>It's Only the Himalayas</Titulo>
    <Preco>45.17</Preco>
    <NumeroEstrelas>2</NumeroEstrelas>
    <Categoria>Travel</Categoria>
  </BookInfo>
</ArrayOfBookInfo>



Como funciona (visão geral):
Faz download da home e extrai as 3 primeiras categorias:
//div[@class='side_categories']//ul//ul/li/a

Para cada categoria:
Percorre todas as páginas (li.next > a) pegando os livros.

Converte:
Preço (decimal)
Estrelas (mapeamento One..Five → 1..5)
Título com HTML decode (WebUtility.HtmlDecode)

Filtra conforme entrada do usuário (valor de preço e/ou estrelas).

Serializa para JSON e XML.

POST do JSON filtrado para https://httpbin.org/post.

Informações de log no console.
