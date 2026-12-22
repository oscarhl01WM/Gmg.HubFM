import { useSyncExternalStore } from "react";

// No permitir envíos hasta que React haya activado los manejadores del formulario.
const subscribe = () => () => {};
const getClientSnapshot = () => true;
const getServerSnapshot = () => false;

export function useClientReady() {
  return useSyncExternalStore(subscribe, getClientSnapshot, getServerSnapshot);
}
