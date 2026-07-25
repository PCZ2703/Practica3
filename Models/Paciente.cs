using System;
using System.Collections.Generic;


namespace ClaseEF.Models
{
    public partial class Paciente
    {
        public int Id { get; set; }

        public string NombrePaciente { get; set; } = null!;

        public string Identificacion { get; set; } = null!;

        public string Telefono { get; set; } = null!;

        public string Correo { get; set; } = null!;

        public DateTime FechaNacimiento { get; set; }

        public string Direccion { get; set; } = null!;



    }
}
