# Simulador de Colisões

Este é um projeto solicitado pelo professor da disciplina de Física 1 da UTFPR para simular a colisão entre partículas.

---

## Requisitos para o funcionamento

- .NET 10.0 ou superior
- Raylib-cs
- ImGuiNET

---

## Modo de instalação das dependências

Ao baixar o arquivo .zip deste repositório você poderá encontrar os arquivos `setup.bat` e `setup.sh`.
Ambos são arquivos de instalação de dependências, cada um para seu respectivo sistema operacional.

No Windows:

Abra o terminal como administrador e execute o arquivo setup.bat

```batch
.\setup.bat
```
**Lembre-se que é necessário estar dentro da pasta extraída para executar o arquivo**

No Linux/MacOS:

Abra o terminal e execute o arquivo setup.sh

```bash
.\setup.sh
```

Caso o sistema não permita a execução do arquivo use o comando:

```bash
chmod +x setup.sh
```

**Nota**: caso ocorra algum erro de instalação, recomendo fortemente verificar outras formas de instalar as dependências do projeto.

---

## Funcionamento do programa

Para executar o programa, estando dentro da pasta do simulador, execute o comando:

```bash
dotnet run
```
Ao iniciar o programa, uma janela aparecerá e a simulação começará instantaneamente.

### Algumas funcionalidades

Durante a simulação é possível pausar a execução pressionando a tecla Espaço ou a tecla P.
É possível clicar em uma partícula e abrir o inspetor para verificar suas propriedades. No inspetor você encontrará:
- Opção de ativar/desativar a senta indicando a direção do movimento da partícula
- Posição X e Y da partícula
- Velocidade X, Y e total da partícula
- Ângulo em relação ao eixo X
- Raio da partícula
- Massa da partícula
- Opções para editar a velocidade X e Y da partícula, raio e cor

## Casos de teste
Quando executado sem nenhum argumento, o programa inicia com as configurações do arquivo config.json (configuração padrão do simulador). Também é possível executar casos de teste especiais (frontal, massas, sinuca e caos), basta adicionar ao lado da chamada do programa o nome do arquivo de teste.

```bash
dotnet run test_nomedoteste.json
```

**Lembrando que se não houverem argumentos, o programa executa a configuração padrão**

---
Este é o simulador, espero que goste e curta a experiência!
