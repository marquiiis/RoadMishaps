# Road Mishaps: guia de funcionamento

Explica o que cada função do mod faz e como cada situação acontece dentro do jogo. Os números são os valores do código
na versão 1.2.0.

Todos os tempos são em **segundos de tempo real**. A velocidade do jogo não muda esses tempos e eles param quando o
jogo está pausado.

---

## 1. Como um acidente começa

O mod confere a cada segundo se já é hora de criar um acidente. Existem quatro jeitos de um acidente começar.

| Gatilho | Quando acontece | Nível |
|---|---|---|
| **Intervalo** | Passou o "Tempo entre acidentes", com uma variação de 15% para mais ou para menos | Sorteado pelas chances (quebra, batida, grave) |
| **Chuva forte** | No momento em que a chuva fica forte (60% ou mais) | Sempre batida ou grave |
| **Mudança brusca de faixa** | Um carro troca de faixa de repente a mais de uns 40 km/h. Só conta depois de passar metade do intervalo desde o último acidente, e tem 50% de chance | Sempre batida ou grave |
| **Forçado (debug)** | Botão "provocar um acidente agora" | Sorteado pelas chances |

Algumas regras valem para todos:
- Nunca passa do "Máximo de acidentes ao mesmo tempo".
- Dois acidentes por intervalo têm pelo menos 30 segundos entre eles, ou metade do intervalo se ela for menor.
- A chuva acelera o relógio. Com chuva no máximo, os acidentes acontecem até 4 vezes mais rápido.

### Qual carro sofre o acidente

O carro escolhido precisa cumprir tudo isto:
- ser carro civil, inteiro (sem reboque), andando a mais de uns 27 km/h;
- estar numa rua pública, dentro da área que a cidade possui;
- não estar envolvido com o mod (preso numa fila, atendendo, etc.);
- estar numa rua que o socorro consegue alcançar: o mod confere, a cada 5 s, quais ruas têm caminho a partir de
  hospitais e quartéis. O acidente forçado ignora essa regra.

Ruas com mais trânsito têm bem mais chance de ser escolhidas. O mod também prefere um carro que tenha outro por perto,
porque assim a batida tem dois veículos.

### O segundo veículo

O segundo veículo é o carro civil mais próximo num raio de 40 m e na mesma altura. A quebra nunca tem segundo
veículo. Se não houver ninguém perto, a batida acontece com um carro só.

---

## 2. Os três níveis

| Nível | O que acontece com o carro | Quem é enviado |
|---|---|---|
| **Quebra** | O carro para na faixa e liga o pisca-alerta | 1 viatura de polícia |
| **Batida** | Dois carros batem, dão um tranco e giram um pouco | Ambulâncias (o valor da opção, no máximo 2) e 1 viatura |
| **Grave** | Batida mais forte, os carros giram mais e podem capotar | Bombeiros, ambulâncias e viaturas, todos pelo valor das opções |

**Capotar:** só no acidente grave, só com carros de passeio, e pela "Chance de tombar". O carro capotado solta
fumaça se os efeitos visuais estiverem ligados.

**Derrapagem na chuva:** com chuva de 20% ou mais, a batida ou o acidente grave começa com o carro derrapando de 5 a
12 m e girando de 25° a 70°. Depois disso o carro mais próximo vira o segundo veículo.

---

## 3. Passo a passo de um acidente

1. **O acidente acontece.** Os carros ficam presos no lugar e ligam o pisca-alerta. Na batida e no acidente grave, o
   mod já calcula onde cada veículo de socorro vai estacionar. Se a cena ficaria em cima de um cruzamento, ela é
   empurrada para trás.
2. **Chamado.** 3 s depois o mod envia o socorro (1 s no acidente forçado). Veja a seção 4.
3. **A caminho.** O socorro vai com sirene, e o trânsito em volta é controlado (seção 6).
4. **Chegada.** O veículo estaciona na sua vaga e a equipe desce (seção 5).
5. **Resultado.** Quando todos chegam, ou quando o prazo estoura, o mod decide como terminou (seção 7).
6. **Limpeza.** A cena fica parada pelo "Tempo para liberar a cena", com uma variação de 25%. A equipe volta para o
   veículo 10 s antes do fim.
7. **Fim.** Os carros batidos somem, o socorro volta para a base e o trânsito é liberado.

---

## 4. Despacho: quem é chamado

Para cada veículo pedido, o mod tenta estas opções na ordem:

1. **Prédio mais próximo com veículo livre.** Conta os veículos que o prédio já tem na rua e compara com a capacidade
   dele. Prédios desligados no botão, abandonados, queimados ou em demolição não contam.
2. **Viatura em patrulha** (opção, só para polícia). Se uma viatura em patrulha estiver mais perto do que a delegacia
   livre, ela atende. Não chama viaturas voltando para a base, levando presos ou atendendo outra emergência.
3. **Veículo extra pago** (opção). Se nenhum prédio tiver veículo livre, sai um extra do prédio mais próximo, mesmo
   lotado. No modo Simulado custa 10.000.
4. **Esperar.** Se nada der certo, o mod tenta de novo a cada 10 s até o prazo acabar.

**Delegacias de trânsito.** Quando pelo menos uma delegacia está marcada como "Usar apenas em ocorrências de
trânsito", a polícia sai só das marcadas. Não existe plano B para as outras delegacias. Veja a seção 9.

**Nunca são enviados:** presídios e helicópteros de polícia.

**Vehicle Selector.** Se esse mod estiver instalado, o Road Mishaps usa o veículo escolhido nele para o prédio.

**Veículo que some no caminho.** Se uma ambulância ou caminhão de bombeiro desaparece antes de chegar, o mod manda um
substituto, até 2 por acidente e só antes do prazo. A polícia não é substituída.

**Quando o veículo nem pode ser enviado.** Se não tem polícia ou bombeiro disponível de jeito nenhum, eles deixam de
ser obrigatórios para aquele acidente. A ambulância continua obrigatória e, se faltar, vem o helicóptero (seção 7).

---

## 5. Chegada e cena

### Quando conta como "chegou"

| Situação | O que o mod faz |
|---|---|
| Na rua do acidente, a até 50 m (30 m na quebra) | Chegou e vai para a vaga |
| Preso na fila a até 90 m e parado por 12 s | Conta como chegou onde está e tenta avançar pela faixa |
| Parado por 3 s na rua do acidente, a até 150 m | Tenta passar pela **contramão** num trajeto controlado pelo mod |
| Parado por 20 s a mais de 150 m | Pede uma **nova rota**, até 2 vezes |

### Onde estaciona

Cada tipo de rua tem um desenho de vagas: rodovia, avenida, rua de mão dupla e rua de mão única.
- **Bombeiros** ficam mais perto dos carros batidos.
- **Ambulâncias** ficam no meio.
- **Polícia** fica nas pontas, fechando a rua.

O primeiro veículo de cada tipo pega a primeira vaga. Se a vaga estiver ocupada ou o caminho até ela estiver
bloqueado, o veículo avança pela própria faixa ou fica onde parou. Na quebra, a viatura para uns 6 m atrás do carro
quebrado, na mesma faixa.

Na cena, o socorro fica com as luzes ligadas mas a sirene desligada.

### Equipe a pé

Depois de estacionar, a equipe desce e anda até os carros batidos:
- 2 socorristas por ambulância;
- 2 bombeiros por caminhão;
- 1 policial por viatura.

---

## 6. Trânsito em volta do acidente

- **Parada antes da cena.** Na batida e no acidente grave, os carros que vêm na direção do acidente param na
  "Distância em que o trânsito para". Se a cena for maior que isso, eles param 12 m antes do fim dela. Na quebra só
  param os carros da faixa bloqueada e da faixa do corredor.
- **Faixa única.** Numa rua de uma faixa, todos param.
- **Passando ao lado.** Os carros na mesma rua, a até 60 m, passam devagar.
- **Desvio de faixa.** A cada segundo, os carros civis são desviados das faixas bloqueadas.
- **Corredor de emergência.** Em ruas de várias faixas, uma faixa fica livre para o socorro passar.
- **Fila liberada.** Quando o socorro chega na fila, os carros parados deixam ele passar.
- **Modo fantasma** (opção). O socorro atravessa os outros carros sem colidir. É irreal, mas evita trânsito travado.

---

## 7. Como o acidente termina

| Situação | Resultado | Dinheiro (modo Simulado) | Duração depois |
|---|---|---|---|
| Todos os obrigatórios chegaram, e a ambulância ou os bombeiros chegaram **dentro do prazo** | Resgatado | Ganha o valor de "ganho" | Tempo de liberar a cena |
| Todos chegaram, mas o resgate chegou **depois do prazo** | Resgatado com atraso | Nada | Tempo de liberar a cena |
| Ambulância não chegou no prazo, ou não pôde ser enviada | **Helicóptero** é chamado | Nada | 45 s depois que pousa |
| Helicóptero sumiu antes de pousar | Falhou | Paga a multa | 8 s |
| Sem helicóptero e passou o prazo + 60 s, com o resgate ainda sem chegar | Falhou | Paga a multa | 8 s |
| Sem helicóptero e passou o prazo + 60 s, com o resgate já no local | Resgatado | Nada | Tempo de liberar a cena |
| Passou o prazo + 240 s no total | Fechado à força | Nada | Na hora |
| Os dois carros batidos sumiram (o jogo apagou) | Fechado | Nada | Na hora |

### Helicóptero

- Sai primeiro do heliponto de saúde mais próximo com helicóptero livre e, se não tiver, do heliponto de bombeiros.
- Não vem para acidentes em túnel ou em via elevada.
- Pousa uns 13 m ao lado do acidente, onde o terreno for plano e sem prédio. Se não achar lugar, pousa na rua, 20 m à
  frente.
- Os socorristas descem e o helicóptero fica 48 s no chão antes de voltar.
- Se não houver helicóptero livre, o mod tenta de novo a cada 5 s.

### Quebra

- Quando a viatura chega, fica 25 s e o carro quebrado é retirado.
- Se nenhuma viatura puder vir, o carro simplesmente volta a andar.
- A quebra nunca dá ganho nem multa.

### No fim

- Os carros batidos são removidos, menos o carro quebrado que ficou sem polícia.
- Todo o socorro volta para a base. As viaturas das delegacias de trânsito voltam direto e não entram em patrulha.
- Os carros parados e os que passavam devagar são liberados.

**Desligar o mod** ("Mod ativado") encerra todos os acidentes na hora, como se tivessem terminado.

---

## 8. Encostar para o socorro (BETA)

Com a opção ligada, os carros à frente de um veículo com sirene vão para o lado e abrem caminho.

- O efeito é **só visual**: o mod desloca o desenho do carro na tela, e a simulação do jogo continua igual.
- Os carros reagem quando o socorro está uns 2,5 s atrás deles, entre 45 e 140 m de distância, conforme a velocidade.
- Os carros que vêm no sentido contrário também cedem quando o socorro precisa usar a contramão.
- **Um carro por vez** (opção): só o carro logo à frente encosta, depois o próximo.
- **Volta para a faixa:** o carro volta quando o socorro já passou e saiu de perto. No trânsito parado, os carros
  ficam encostados até a fila andar.

**Abordagem policial (BETA)** existe no código, mas está desativada e aparece cinza no menu.

---

## 9. Delegacias de trânsito

- Para marcar, abra o painel de uma delegacia e marque "Usar apenas em ocorrências de trânsito".
- A delegacia marcada para de atender crimes. Nem o prédio nem as viaturas dela pegam chamados de crime.
- Enquanto houver uma marcada, a polícia dos acidentes sai **só** das marcadas. Com "Viaturas em patrulha podem
  atender" ligado, só as viaturas delas são chamadas.
- A marcação fica salva na cidade e some se o prédio for demolido.
- Presídios e heliportos de polícia não podem ser marcados.

---

## 10. Opções do menu

| Opção | Padrão | Faixa | O que faz |
|---|---|---|---|
| Idioma | Automático | 11 idiomas | Idioma dos textos do mod |
| Mod ativado | Ligado | | Desligado, encerra os acidentes e não cria novos |
| Tempo entre acidentes | 240 s | 10 a 3600 | Intervalo médio entre acidentes |
| Máximo de acidentes ao mesmo tempo | 2 | 1 a 5 | Limite de acidentes simultâneos |
| Chance de quebra / batida / grave | 30 / 40 / 30 | 0 a 100 | Proporção entre os três níveis. Não precisam somar 100 |
| Viaturas em acidentes graves | 2 | 1 a 4 | A quebra e a batida usam sempre 1 |
| Ambulâncias | 1 | 1 a 4 | Na batida, no máximo 2 |
| Caminhões de bombeiro | 1 | 1 a 4 | Só no acidente grave |
| Enviar um extra por 10.000 | Desligado | | Seção 4 |
| Viaturas em patrulha podem atender | Desligado | | Seção 4 |
| Modo fantasma | Desligado | | O socorro atravessa os carros |
| Chance de tombar | 25% | 0 a 100 | Só no acidente grave |
| Prazo para o socorro chegar | 180 s | 60 a 600 | Define o ganho, o helicóptero e a falha |
| Tempo para liberar a cena | 45 s | 20 a 300 | Com variação de 25% |
| Distância em que o trânsito para | 30 m | 15 a 60 | Seção 6 |
| Modo de jogo | Sandbox | Sandbox / Simulado | No Sandbox não há ganho, multa nem custo de extra |
| Ganho | 25.000 | 0 a 100.000 | Resgate dentro do prazo |
| Multa | 75.000 | 0 a 200.000 | Resgate que falhou |
| Mensagens no Chirper | Ligado | | Resultado, multa, helicóptero, extra |
| Efeitos visuais | Ligado | | Fumaça dos capotados e pisca-alerta |
| Mostrar o botão do mod na tela | Ligado | | Botão arrastável que abre as mesmas opções no jogo |
| Encostar (BETA) | Desligado | | Seção 8 |
| Um carro por vez | Desligado | | Seção 8 |
| Escrever log de depuração | Ligado | | Linhas `[RoadMishaps]` no output_log.txt |
| Provocar um acidente agora | | | Cria um acidente na hora e leva a câmera até ele |

---

## 11. Na tela

- **Ícones** aparecem em cima de cada acidente. A cor diz o nível: **verde** é quebra, **laranja** é batida e
  **vermelho com "!"** é acidente grave. Em cima do ícone aparece a distância da câmera até o acidente. O ícone diminui
  com a distância, fica transparente depois de 1 km e some a partir de 8 km.
- **Setas:** clicar no ícone mostra uma seta sobre cada veículo de socorro daquele acidente, tanto dos que estão a
  caminho quanto dos que já estão no local. **Vermelha** é bombeiro, **azul** é polícia e **branca** é ambulância ou
  helicóptero. Clicar de novo esconde as setas.
- **Chirper:** as mensagens vêm da "Central de Emergência" e o X apaga cada uma.
- **Status do veículo:** quem está indo para o acidente aparece como "Atendendo acidente".
- **Ao carregar a cidade**, o Chirper mostra a versão ativa e avisa se houver duas cópias do mod ligadas (Oficina e
  pasta local).

---

## 12. Compatibilidade e limites

- Funciona com e sem o **TM:PE**.
- É compatível com o **Right of Way**: os veículos presos voltam para o lugar depois do ajuste visual dele.
- **Mods de prédio com IA própria:** a capacidade é lida por reflexão quando dá.
- **Transfer Manager e regras de distrito:** o mod escolhe sozinho o prédio mais próximo e não segue as regras de
  distrito desses mods.
- **Mods de patrulha:** viaturas em patrulha contam como fora da delegacia. Com muitas na rua, as delegacias parecem
  cheias. Use "Viaturas em patrulha podem atender" ou "Enviar um extra".
- **Salvar:** os acidentes não são salvos. Ao carregar, nenhum acidente continua. O mod limpa os estados dele antes de
  salvar, então o save fica limpo.
- **Para outros mods:** existe o evento `AccidentEvents.AccidentCleared`, disparado quando um acidente termina.

---

## 13. Dúvidas comuns

**Só veio uma viatura.**
Os outros carros estavam ocupados ou na rua, ou só a quebra e a batida estavam acontecendo, que usam 1 viatura. Veja
"Dispatch: no free Police" no log.

**O helicóptero veio.**
A ambulância não chegou no prazo, não havia ambulância livre, ou ela não tinha caminho até o acidente.

**Nada acontece.**
Confira se o mod está ativado e se já não há o máximo de acidentes ao mesmo tempo. Também confira se há carros andando
em ruas que hospitais e quartéis conseguem alcançar.

**O trânsito travou.**
Ligue o modo fantasma, ou diminua a distância de parada e o tempo de liberar a cena.

**Um acidente sumiu de repente.**
Desligar o mod encerra todos. Se o jogo apagar os dois carros batidos, o acidente também fecha.
