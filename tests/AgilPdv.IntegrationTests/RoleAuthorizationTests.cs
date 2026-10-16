using System.Reflection;
using AgilPdv.Api.Controllers;
using Microsoft.AspNetCore.Authorization;

namespace AgilPdv.IntegrationTests;

public class RoleAuthorizationTests
{
    [Fact]
    public void EndpointsDeGestaoExigemPerfilAdministrador()
    {
        AssertAdmin(typeof(UsuariosController));
        AssertAdmin(typeof(FornecedoresController));
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.Criar))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.CriarSimplificado))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.Atualizar))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.MovimentarSaldoDevedor))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.AtualizarLimiteCredito))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.ObterHistoricoSaldo))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.ObterMovimentacoes))!);
        AssertAdmin(typeof(ClientesController).GetMethod(nameof(ClientesController.ObterMovimentacoesPorUsuario))!);
        AssertAdmin(typeof(FinanceiroController).GetMethod(nameof(FinanceiroController.CriarContaReceber))!);
        AssertAdmin(typeof(FinanceiroController).GetMethod(nameof(FinanceiroController.ObterHistoricoContaReceber))!);
        AssertAdmin(typeof(FinanceiroController).GetMethod(nameof(FinanceiroController.CriarContaPagar))!);
        AssertAdmin(typeof(FinanceiroController).GetMethod(nameof(FinanceiroController.ObterContasPagar))!);
        AssertAdmin(typeof(FinanceiroController).GetMethod(nameof(FinanceiroController.BaixarContaPagar))!);
        AssertAdmin(typeof(VendasController).GetMethod(nameof(VendasController.Cancelar))!);
        AssertAdmin(typeof(ProdutosController).GetMethod(nameof(ProdutosController.RegistrarEntradaEstoque))!);
        AssertAdmin(typeof(ProdutosController).GetMethod(nameof(ProdutosController.RegistrarSaidaEstoque))!);
    }

    private static void AssertAdmin(MemberInfo member)
    {
        Assert.Contains(
            member.GetCustomAttributes<AuthorizeAttribute>(inherit: false),
            authorization => authorization.Roles == "Administrador");
    }
}
