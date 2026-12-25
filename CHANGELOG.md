# Histórico de versões

## 1.1.3 (25/12/2026)

### Corrigido
- **Versão do driver NVIDIA com zero** aparecia sem ele: `566.03` virava `566.3`, um número que não existe no
  site da NVIDIA. A comparação entre versões já estava certa; mudou só o que aparece na tela.

## 1.1.2 (24/12/2026)

### Corrigido
- **Placas Gigabyte antigas** (`AB350M-Gaming 3`, `AX370-Gaming K5` e parecidas) não tinham o chipset AMD
  reconhecido e ficavam só com o driver do Windows Update.

### Testes
- A instalação dos runtimes agora é testada: sem `winget`, sem internet, só o que falta e conferência depois.
- A conferência de assinatura agora é testada com arquivo adulterado que mantém o nome do fabricante e com
  certificado falso em nome da NVIDIA. O teste anterior não acusaria se o programa ignorasse a validade da assinatura.

## 1.1.1 (24/12/2026)

### Corrigido
- **Chipset AMD instalado aparecia como falha:** o instalador atual da AMD devolve um código que ela não documenta.
  Agora vale a versão que ficou instalada. O contrário também foi corrigido: se a versão não mudar, não aparece
  mais "instalado".
- Quando algo ficava pendente, abria sempre a página do fabricante da placa de vídeo. Agora abre só a página
  oficial do que faltou.

## 1.1.0 (24/12/2026)

### Corrigido
- **Desfazer depois de otimizar mais de uma vez** não voltava ao original: só o último diário era
  usado, e ele guardava valores já otimizados. Agora volta ao estado de antes da primeira vez.
- **RTX 40 e 50 de desktop** apareciam como "modelo não encontrado", porque a NVIDIA escreve o nome
  delas de outro jeito no catálogo.
- **Notebooks com GTX 1650, 1050 Ti e outros modelos repetidos** recebiam o instalador de desktop.
- **Placa NVIDIA em PC recém-formatado** não era reconhecida, por ainda não ter nome.
- **PCs de 16 GB** nunca recebiam o ajuste de "16 GB ou mais": a memória visível é sempre um pouco menor.
- **HAGS** não era ligado em nenhuma Radeon RX 6000/7000. Agora quem responde é o driver de vídeo.
- **Runtimes** podiam travar até o tempo limite e aparecer como falha, por causa da saída do `winget`.
- Sem internet, as páginas oficiais prometidas não eram abertas.
- `optimize.bat` e `restore.bat` fechavam a janela antes de dar para ler o resultado.
- Os emojis saíam como `??` e cada item de lista fazia o computador apitar.
- Falha na rede (`netsh`) aparecia como sucesso; agora ela também entra no diário e é desfeita.
- Quando a senha do UAC era de outra conta, os ajustes de mouse e teclado iam para essa conta.
- Um diário com linha ilegível era restaurado pela metade, sem aviso.

### Mudou
- O status mostra **todos** os ajustes (antes, só 5) e, como `--check-drivers`, não pede mais Administrador.
- O Godot é procurado no PC; antes, só um nome de arquivo fixo era configurado.
- .NET Desktop Runtime 10 na lista de runtimes: o 8 saiu de suporte em novembro de 2026.
- Firmware e BIOS oferecidos pelo Windows Update não são mais instalados sozinhos.
- Diário adulterado não consegue mais gravar fora dos ajustes do programa, e os instaladores são
  baixados numa pasta em que só Administradores entram.
- O motor em JavaScript, uma cópia sem diário por valor, foi substituído por um lançador do `.exe`.

### Removido
Valores que nenhum componente do Windows 11 lê, ou que já eram o padrão: `DirectXShaderCacheSize`,
`Direct3D\MaxFrameLatency`, `LargeSystemCache`, `GPU Priority`, `SFIO Priority`, `TCPNoDelay` (só o MSDTC
lê), `DWM\Composition`, `EnableAeroPeek` e a prioridade do `csrss.exe`.

## 1.0.0

Primeira versão: motor nativo em C#, Ponto de Restauração, diário por valor e motor de drivers.
