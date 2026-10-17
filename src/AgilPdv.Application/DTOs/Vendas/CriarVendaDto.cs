using System.Collections.Generic;

namespace AgilPdv.Application.DTOs.Vendas;

public class CriarVendaDto
{
    public long? CaixaId { get; set; }
    public long? UsuarioId { get; set; }
    public long? ClienteId { get; set; }
    public string? EnderecoEntrega { get; set; }
    public string? VoucherCodigo { get; set; }

    public List<CriarItemVendaDto> Itens { get; set; } = new();
    public List<CriarPagamentoVendaDto> Pagamentos { get; set; } = new();
}
