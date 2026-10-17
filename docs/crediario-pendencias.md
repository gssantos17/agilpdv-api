# Fluxo de crediário e decisões pendentes

## Regras implementadas

- A venda em crediário exige cliente e valida o saldo disponível antes de ser concluída.
- Limite de crédito zero desabilita novas operações a crédito. Reduzir o limite a zero não remove dívida já existente.
- O valor pago em crediário gera uma conta a receber vinculada à venda, com vencimento padrão em 30 dias. A venda pode combinar crediário com outras formas de pagamento.
- Contas a receber permitem pagamentos parciais positivos, limitados ao saldo em aberto. Títulos quitados ou cancelados não aceitam pagamentos.
- Uma venda com conta parcialmente paga não pode ser cancelada até a quitação do título. Para venda ainda não paga, o cancelamento estorna o saldo de crediário em aberto, cancela o título pendente e devolve os produtos ao estoque.

## Decisões de produto ainda pendentes

O sistema cria um título por venda com prazo padrão de 30 dias. Avaliar se o processo comercial precisa de vencimentos configuráveis, parcelamento, consolidação em fatura mensal ou baixa de pagamento geral do cliente por ordem dos títulos mais antigos. O modelo atual não agenda parcelas nem distribui automaticamente um pagamento geral do cliente entre várias contas.
