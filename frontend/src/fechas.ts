// RD-11: un instante se guarda en UTC y se muestra igual en todas las pantallas: en la hora del negocio (Santo Domingo) y
// con el formato de República Dominicana, sin importar el idioma ni la zona horaria del navegador. Antes cada pantalla usaba
// los del navegador y el historial de auditoría los de Santo Domingo: el mismo instante se leía distinto según la pantalla.
export function fechaHora(valor: string | null | undefined) {
  return valor ? new Date(valor).toLocaleString('es-DO', { timeZone: 'America/Santo_Domingo' }) : '—'
}
