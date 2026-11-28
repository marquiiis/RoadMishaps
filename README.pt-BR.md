# Road Mishaps

![Road Mishaps](art/PreviewImage.png)

Acidentes de trânsito para Cities: Skylines (CS1). Os carros batem, a pista trava, e a polícia, a ambulância e
os bombeiros precisam chegar lá no meio do trânsito.

Oficina: https://steamcommunity.com/sharedfiles/filedetails/?id=3825604568
English: [README.md](README.md)

## O que faz

- Acidentes aleatórios dentro da cidade. Os carros batidos ficam na pista até o socorro terminar
- O trânsito para antes do acidente e passa pelas faixas livres
- O socorro sai da base mais próxima, estaciona em volta dos carros batidos e as equipes descem a pé
- A polícia fecha a pista nas duas pontas do local
- Na rodovia, uma faixa fica livre como corredor. Em via de mão dupla, o socorro pode usar a contramão
- Se ninguém chegar a tempo, um helicóptero pousa do lado do acidente
- Três níveis de acidente: veículo quebrado (ícone verde), batida (laranja) e grave (vermelho), cada um com seu socorro
- Delegacia de trânsito: marque uma delegacia e ela só atende acidente, sem chamado de crime
- Opcional: uma viatura em patrulha pode atender o acidente se estiver mais perto que a delegacia
- Beta: o trânsito abre caminho para veículos com sirene ligada

Funciona com e sem TM:PE. Precisa do [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402).

Se você só quer jogar, assine na Oficina. Este repositório é pra quem quer ler o código, compilar ou ajudar com bugs.

## Compilar

Precisa do .NET SDK e do jogo instalado.

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Cities_Skylines"
```

O `GameDir` é a pasta que tem o `Cities_Data`. Depois do build, a dll é copiada para
`%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\RoadMishaps`, então dá para testar na hora.

## Onde fica cada coisa

```
src/
  Accidents/     ciclo do acidente, escolha do carro, alcance, dinheiro
  Response/      despacho, equipes a pé, helicópteros, contramão
  Scene/         derrapagem, capotamento, onde cada viatura estaciona
  Traffic/       estado dos veículos, rotas, abrir caminho
  Patches/       hooks do Harmony
  UI/            opções, painel no jogo, ícones, Chirper
  Config/        configurações
  Localization/  traduções (11 idiomas)
docs/GUIA.md     como tudo funciona, em detalhe
```

## Observações

- Na Beta, os carros só são deslocados no desenho (`Vehicle.RenderInstance`), sem mexer na simulação. Por isso
  não tremem nem perdem a rota. A ideia veio do
  [Right of Way](https://steamcommunity.com/sharedfiles/filedetails/?id=3808510434), do Simlor. Se você usa
  ele, deixe a opção Beta desligada.
- A abordagem policial aleatória está no código (`src/Traffic/TrafficStops.cs`), mas desligada por enquanto. Ainda
  não está pronta.
- Ligue "Escrever log de depuração" e procure `[RoadMishaps]` no `output_log.txt`. Nas opções também tem um
  botão para provocar um acidente na hora.

## Problemas conhecidos

- Em curva ou ladeira, as viaturas paradas podem ficar meio tortas
- Com muitos mods que mexem na IA dos veículos, coisas estranhas podem acontecer. Me avisa

Bugs e ideias: abra uma issue aqui ou poste na discussão de bugs da Oficina. Pull request é bem-vindo, só mantenha
pequeno e teste com e sem TM:PE.

## Licença

MIT
