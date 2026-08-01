using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public class UsuarioService : IUsuarioService
{
    private readonly IUsuarioRepository _usuarioRepository;

    public UsuarioService(IUsuarioRepository usuarioRepository)
    {
        _usuarioRepository = usuarioRepository;
    }

    public async Task<UsuarioResponseDto> ObterPorIdAsync(long id)
    {
        var usuario = await _usuarioRepository.ObterPorIdAsync(id);

        if (usuario == null)
            throw new NaoEncontradoException($"Usuário com ID '{id}' não foi encontrado.");

        return usuario.Adapt<UsuarioResponseDto>();
    }

    public async Task<IEnumerable<UsuarioResponseDto>> ObterTodosAsync()
    {
        var usuarios = await _usuarioRepository.ObterTodosAsync();
        return usuarios.Adapt<IEnumerable<UsuarioResponseDto>>();
    }

    public async Task<UsuarioResponseDto> CriarAsync(CriarUsuarioDto dto)
    {
        // Validação de unicidade do login
        var usuarioExistente = await _usuarioRepository.ObterPorLoginAsync(dto.Login);
        if (usuarioExistente != null)
        {
            throw new RegraDeNegocioException($"Já existe um usuário cadastrado com o login '{dto.Login}'.");
        }

        var usuario = dto.Adapt<Usuario>();

        // Gera o Hash da senha utilizando BCrypt
        usuario.SenhaHash = BCrypt.Net.BCrypt.HashPassword(dto.Senha);
        usuario.CriadoEm = DateTime.UtcNow;

        var id = await _usuarioRepository.CriarAsync(usuario);

        var usuarioCriado = await _usuarioRepository.ObterPorIdAsync(id);

        return usuarioCriado!.Adapt<UsuarioResponseDto>();
    }

    public async Task AtualizarAsync(long id, AtualizarUsuarioDto dto)
    {
        var usuarioExistente = await _usuarioRepository.ObterPorIdAsync(id);
        if (usuarioExistente is null)
        {
            throw new NaoEncontradoException($"Usuário com ID '{id}' não foi encontrado.");
        }

        // Se o login mudou, verifica se já pertence a outro usuário
        if (!string.Equals(usuarioExistente.Login, dto.Login, StringComparison.OrdinalIgnoreCase))
        {
            var outroUsuario = await _usuarioRepository.ObterPorLoginAsync(dto.Login);
            if (outroUsuario != null && outroUsuario.Id != id)
            {
                throw new RegraDeNegocioException($"O login '{dto.Login}' já está sendo utilizado por outro usuário.");
            }
        }

        dto.Adapt(usuarioExistente);
        usuarioExistente.AtualizadoEm = DateTime.UtcNow;

        await _usuarioRepository.AtualizarAsync(usuarioExistente);
    }

    public async Task AlterarSenhaAsync(long id, AlterarSenhaUsuarioDto dto)
    {
        var usuario = await _usuarioRepository.ObterPorIdAsync(id);
        if (usuario is null)
        {
            throw new NaoEncontradoException($"Usuário com ID '{id}' não foi encontrado.");
        }

        // Valida se a senha atual confere
        if (!BCrypt.Net.BCrypt.Verify(dto.SenhaAtual, usuario.SenhaHash))
        {
            throw new RegraDeNegocioException("A senha atual informada está incorreta.");
        }

        var novaSenhaHash = BCrypt.Net.BCrypt.HashPassword(dto.NovaSenha);

        await _usuarioRepository.AlterarSenhaAsync(id, novaSenhaHash);
    }

    public async Task AlterarStatusAsync(long id, AlterarStatusUsuarioDto dto)
    {
        var alterado = await _usuarioRepository.AlterarStatusAsync(id, dto.Ativo);

        if (!alterado)
            throw new NaoEncontradoException($"Usuário com ID '{id}' não foi encontrado.");
    }
}