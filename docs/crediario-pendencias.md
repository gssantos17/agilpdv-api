# Pendências mapeadas do crediário

## Fluxo existente

- A venda em crediário exige cliente, tanto no PDV quanto na validação do domínio.
- A venda valida o saldo de crédito disponível e atualiza o saldo devedor dentro da transação da venda.
- A parte paga em crediário gera uma conta a receber ligada à venda, com vencimento fixo em 30 dias.
- A conta aceita pagamentos parciais e integra o pagamento ao saldo devedor do cliente.
- A venda pode ser combinada com outras formas de pagamento.

## Correções necessárias

1. **Cancelamento com conta parcialmente paga:** `VendaService.CancelarAsync` subtrai do saldo devedor o valor original integral do crediário, enquanto `FinanceiroRepository.CancelarContasReceberPorVendaId` cancela somente contas pendentes. Uma conta parcial pode continuar aberta, e o saldo pode ser reduzido além do devido se o cliente tiver outras contas. Corrigir para cancelar/estornar com base no saldo em aberto e preservar o histórico financeiro.
2. **Limite de crédito zero:** `VendaDomainService.ValidarClienteEFiado` calcula `SaldoDisponivel = LimiteCredito - SaldoDevedor` e bloqueia valores positivos quando o limite é zero. `ClienteRepository.AdicionarSaldoDevedor` trata `limite_credito <= 0` como sem limite. Definir uma única semântica para zero e alinhar a validação antecipada e a atualização atômica.

## Decisão de produto ainda necessária

O sistema cria um título por venda com prazo padrão de 30 dias. Confirmar se isso atende ao comércio ou se serão necessários vencimentos configuráveis, parcelamento, consolidação em fatura mensal ou baixa de pagamentos por ordem dos títulos mais antigos. O modelo atual não agenda parcelas nem distribui automaticamente um pagamento geral do cliente entre várias contas.
