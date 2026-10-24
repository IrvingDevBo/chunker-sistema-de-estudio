// Ids de las pestañas (change study-core-ai-tutor-loop-and-pause, tarea 2.4, F5).
// QUÉ: las funciones que arman el id del `tab` y del `tabpanel` de un Tabs.
// POR QUÉ viven aparte: un archivo .tsx de componentes que también exporta funciones hace que
// react-refresh (react/only-export-components) avise y pierda el recargado en caliente. Así
// Tabs.tsx solo exporta el componente.

/** Id del elemento `tab` de una pestaña; el panel lo usa en aria-labelledby. */
export const tabId = (prefix: string, id: string) => `${prefix}-tab-${id}`
/** Id del único panel visible; todas las pestañas lo referencian con aria-controls. */
export const panelId = (prefix: string) => `${prefix}-panel`
