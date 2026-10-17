using System.ComponentModel.DataAnnotations;

namespace AgilPdv.Application.DTOs.Categorias;

public class CategoriaRequestDto
{
    [Required(ErrorMessage = "A descrição da categoria é obrigatória.")]
    [StringLength(100, ErrorMessage = "A descrição não pode exceder 100 caracteres.")]
    public string Descricao { get; set; } = string.Empty;
}
