using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace SigesTI.Web.Models
{
    public class Personal
    {
        [Key]
        public int Id { get; set; } // Nota: Si en tu base de datos se llama IdPersonal, déjalo como IdPersonal

        [Required(ErrorMessage = "El nombre es obligatorio")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El área es obligatoria")]
        public string Area { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Correo inválido")]
        public string Correo { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        // NUEVOS CAMPOS AGREGADOS CON ÉXITO
        [Required(ErrorMessage = "El puesto es obligatorio")]
        public string Puesto { get; set; } = string.Empty;

        public bool EsResponsable { get; set; } = false;

        public string? UnidadesRed { get; set; }

        public int Orden { get; set; }

        // Usuario del sistema de la persona (a él le llegan las notificaciones de solicitudes)
        public int? IdUsuario { get; set; }

        // Puede autorizar solicitudes de requerimiento (aparece en "Autorización" al generar)
        public bool PuedeAutorizar { get; set; }

        // Al eliminarla ya no aparece para elegirla, pero se conserva para el historial
        public bool Eliminado { get; set; }

        public DateTime? FechaEliminado { get; set; }

        // Agrega una unidad de red a la lista separada por comas, sin repetirla
        public void AgregarUnidadRed(string unidad)
        {
            unidad = unidad.Trim();
            if (unidad == "") return;

            var unidades = (UnidadesRed ?? "")
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            if (unidades.Contains(unidad, StringComparer.OrdinalIgnoreCase)) return;

            unidades.Add(unidad);
            UnidadesRed = string.Join(", ", unidades);
        }
    }
}