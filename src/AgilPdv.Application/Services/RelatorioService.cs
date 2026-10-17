using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Services;

public sealed class RelatorioService : IRelatorioService
{
    private const int MaximoDiasRelatorio = 366;
    private const int TamanhoMaximoPaginaAnalitica = 100;
    private readonly IRelatorioRepository _relatorioRepository;
    private readonly TimeZoneInfo _fusoHorario;

    public RelatorioService(
        IRelatorioRepository relatorioRepository,
        TimeZoneInfo fusoHorario)
    {
        _relatorioRepository = relatorioRepository;
        _fusoHorario = fusoHorario;
    }

    public async Task<RelatorioVendasDto> ObterVendasAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        ValidarPeriodo(dataInicio, dataFim);
        var (inicioUtc, fimUtc) = ObterIntervaloUtc(dataInicio, dataFim);

        var dados = await _relatorioRepository.ObterVendasAsync(
            inicioUtc,
            fimUtc,
            _fusoHorario.Id);

        return new RelatorioVendasDto(
            dataInicio.ToDateTime(TimeOnly.MinValue),
            dataFim.ToDateTime(TimeOnly.MinValue),
            new ResumoVendasDto(
                dados.Resumo.QuantidadeVendas,
                dados.Resumo.QuantidadeCanceladas,
                dados.Resumo.FaturamentoTotal,
                dados.Resumo.TicketMedio),
            dados.FormasPagamento.Select(forma =>
            {
                var codigoValido = short.TryParse(
                    forma.CodigoFormaPagamento,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var codigo);

                var descricao = codigoValido &&
                    Enum.IsDefined(typeof(FormaPagamento), (FormaPagamento)codigo)
                    ? ObterDescricao((FormaPagamento)codigo)
                    : "Outros";

                return new VendaPorFormaPagamentoDto(
                    codigoValido ? codigo : (short)FormaPagamento.Outros,
                    descricao,
                    forma.QuantidadePagamentos,
                    forma.ValorTotal);
            }).ToArray(),
            dados.ProdutosMaisVendidos.Select(produto =>
                new ProdutoMaisVendidoDto(
                    produto.ProdutoId,
                    produto.NomeProduto,
                    produto.QuantidadeVendida,
                    produto.ValorVendido)).ToArray(),
            dados.VendasPorDia.Select(venda =>
                new VendaPorDiaDto(
                    venda.Data,
                    venda.QuantidadeVendas,
                    venda.Faturamento)).ToArray());
    }

    public async Task<ListaPaginada<VendaAnaliticaDto>> ObterVendasAnaliticasAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite,
        bool incluirTodas = false)
    {
        ValidarPeriodo(dataInicio, dataFim);
        if (pagina < 1)
        {
            throw new RegraDeNegocioException("O número da página deve ser maior que zero.");
        }

        if (limite < 1 || limite > TamanhoMaximoPaginaAnalitica)
        {
            throw new RegraDeNegocioException(
                $"O limite da página deve estar entre 1 e {TamanhoMaximoPaginaAnalitica}.");
        }

        var (inicioUtc, fimUtc) = ObterIntervaloUtc(dataInicio, dataFim);
        var vendas = await _relatorioRepository.ObterVendasAnaliticasAsync(
            inicioUtc,
            fimUtc,
            _fusoHorario.Id,
            pagina,
            limite,
            incluirTodas);

        return new ListaPaginada<VendaAnaliticaDto>(
            vendas.Itens.Select(venda => new VendaAnaliticaDto(
                venda.VendaId,
                venda.NumeroSequencial,
                venda.DataHora,
                venda.NomeOperador,
                venda.NomeCliente,
                venda.Total,
                venda.Status,
                FormatarPagamentos(venda.Pagamentos),
                venda.EnderecoEntrega)),
            vendas.TotalRegistros,
            vendas.PaginaAtual,
            vendas.TamanhoPagina);
    }

    private void ValidarPeriodo(DateOnly dataInicio, DateOnly dataFim)
    {
        if (dataFim < dataInicio)
        {
            throw new RegraDeNegocioException(
                "A data final deve ser igual ou posterior à data inicial.");
        }

        if (dataFim == DateOnly.MaxValue)
        {
            throw new RegraDeNegocioException(
                "A data final está fora do intervalo suportado.");
        }

        var quantidadeDias = dataFim.DayNumber - dataInicio.DayNumber + 1;
        if (quantidadeDias > MaximoDiasRelatorio)
        {
            throw new RegraDeNegocioException(
                $"O período do relatório não pode exceder {MaximoDiasRelatorio} dias.");
        }
    }

    private (DateTime InicioUtc, DateTime FimUtc) ObterIntervaloUtc(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var inicioLocal = dataInicio.ToDateTime(TimeOnly.MinValue);
        var fimLocalExclusivo = dataFim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return (
            TimeZoneInfo.ConvertTimeToUtc(inicioLocal, _fusoHorario),
            TimeZoneInfo.ConvertTimeToUtc(fimLocalExclusivo, _fusoHorario));
    }

    private static string FormatarPagamentos(string pagamentos)
    {
        if (string.IsNullOrWhiteSpace(pagamentos))
        {
            return "Sem pagamento registrado";
        }

        return string.Join(
            " | ",
            pagamentos.Split('|', StringSplitOptions.RemoveEmptyEntries)
                .Select(pagamento =>
                {
                    var partes = pagamento.Split(':', 2);
                    if (partes.Length != 2 ||
                        !decimal.TryParse(
                            partes[1],
                            NumberStyles.Number,
                            CultureInfo.InvariantCulture,
                            out var valor))
                    {
                        return pagamento;
                    }

                    var forma = short.TryParse(
                        partes[0],
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out var codigo) &&
                        Enum.IsDefined(typeof(FormaPagamento), (FormaPagamento)codigo)
                            ? ObterDescricao((FormaPagamento)codigo)
                            : "Outros";

                    return $"{forma}: {valor.ToString("C", CultureInfo.GetCultureInfo("pt-BR"))}";
                }));
    }

    private static string ObterDescricao(FormaPagamento formaPagamento)
    {
        var membro = typeof(FormaPagamento).GetMember(formaPagamento.ToString()).FirstOrDefault();
        var descricao = membro?.GetCustomAttribute<DescriptionAttribute>()?.Description;
        if (string.IsNullOrWhiteSpace(descricao))
        {
            return formaPagamento.ToString();
        }

        var separador = descricao.IndexOf(" - ", StringComparison.Ordinal);
        return separador >= 0 ? descricao[(separador + 3)..] : descricao;
    }
}
