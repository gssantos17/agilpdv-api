using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Fornecedores;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Platform.Abstractions.Extensions;
using Mapster;

namespace AgilPdv.Application.Services;

public class FornecedorService : IFornecedorService
{
    private readonly IFornecedorRepository _fornecedorRepository;
    private readonly IFornecedorDomainService _fornecedorDomainService;

    public FornecedorService(
        IFornecedorRepository fornecedorRepository,
        IFornecedorDomainService fornecedorDomainService)
    {
        _fornecedorRepository = fornecedorRepository;
        _fornecedorDomainService = fornecedorDomainService;
    }

    public async Task<FornecedorResponseDto> ObterPorIdAsync(long id)
    {
        var fornecedor = await _fornecedorRepository.ObterPorIdAsync(id);

        if (fornecedor == null)
            throw new NaoEncontradoException($"Fornecedor com ID '{id}' não foi encontrado.");

        return fornecedor.Adapt<FornecedorResponseDto>();
    }

    public async Task<FornecedorResponseDto> ObterPorCnpjAsync(string cnpj)
    {
        var fornecedor = await _fornecedorRepository.ObterPorCnpjAsync(cnpj);

        if (fornecedor == null)
            throw new NaoEncontradoException($"Fornecedor com CNPJ '{cnpj}' não foi encontrado.");

        return fornecedor.Adapt<FornecedorResponseDto>();
    }

    public async Task<IEnumerable<FornecedorResponseDto>> ObterTodosAsync()
    {
        var fornecedores = await _fornecedorRepository.ObterTodosAsync();
        return fornecedores.Adapt<IEnumerable<FornecedorResponseDto>>();
    }

    public async Task<FornecedorResponseDto> CriarAsync(CriarFornecedorDto dto)
    {

        dto.Cnpj = dto.Cnpj.RemoverMascara();
        dto.Telefone = dto.Telefone.RemoverMascara();


        await _fornecedorDomainService.ValidarCnpjDisponivelAsync(dto.Cnpj);

        var fornecedor = dto.Adapt<Fornecedor>();
        fornecedor.CriadoEm = DateTime.UtcNow;

        var id = await _fornecedorRepository.CriarAsync(fornecedor);
        var fornecedorCriado = await _fornecedorRepository.ObterPorIdAsync(id);

        return fornecedorCriado!.Adapt<FornecedorResponseDto>();
    }

    public async Task AtualizarAsync(long id, AtualizarFornecedorDto dto)
    {
        var fornecedorExistente = await _fornecedorRepository.ObterPorIdAsync(id);
        if (fornecedorExistente is null)
        {
            throw new NaoEncontradoException($"Fornecedor com ID '{id}' não foi encontrado.");
        }


        dto.Cnpj = dto.Cnpj.RemoverMascara();
        dto.Telefone = dto.Telefone.RemoverMascara();
        await _fornecedorDomainService.ValidarCnpjDisponivelAsync(dto.Cnpj, id);

        dto.Adapt(fornecedorExistente);

        await _fornecedorRepository.AtualizarAsync(fornecedorExistente);
    }
}
