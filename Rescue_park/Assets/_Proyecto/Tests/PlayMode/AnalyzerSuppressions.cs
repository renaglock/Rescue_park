using System.Diagnostics.CodeAnalysis;

// calidad.md pide nombrar las pruebas Metodo_Situacion_Resultado, con guiones bajos.
[assembly: SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Nombres de prueba Metodo_Situacion_Resultado (calidad.md)")]
// Cada espera de una prueba dura distinto y corre una sola vez: guardar el WaitForSeconds no ahorra nada.
[assembly: SuppressMessage("Performance", "UNT0038:Cache WaitForSeconds invocations", Justification = "Pruebas: cada espera corre una vez")]
