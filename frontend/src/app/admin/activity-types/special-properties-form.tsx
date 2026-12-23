"use client";

import { useId, useState } from "react";
import { lookupActivityProperty, type ActivityPropertyMetadata, type NewSpecialProperty } from "./activity-types-client";
import styles from "./activity-type-form.module.css";

type Props = { value: NewSpecialProperty[]; onChange: (value: NewSpecialProperty[]) => void; disabled?: boolean };

export function SpecialPropertiesForm({ value, onChange, disabled = false }: Props) {
  const id = useId();
  const [origin, setOrigin] = useState<"local" | "remote">("local");
  const [name, setName] = useState("");
  const [localType, setLocalType] = useState<"text" | "textarea">("text");
  const [remoteName, setRemoteName] = useState("");
  const [property, setProperty] = useState<ActivityPropertyMetadata | null>(null);
  const [required, setRequired] = useState<"" | "true" | "false">("");
  const [searching, setSearching] = useState(false);
  const [error, setError] = useState("");

  async function search() {
    if (!remoteName.trim() || searching || disabled) return;
    setSearching(true);
    setError("");
    setProperty(null);
    try { setProperty(await lookupActivityProperty(remoteName.trim())); }
    catch (cause) { setError(cause instanceof Error ? cause.message : "No fue posible buscar la propiedad."); }
    finally { setSearching(false); }
  }

  function add() {
    if (disabled || searching || required === "") return;
    const isRequiredForCompletion = required === "true";
    if (origin === "local") {
      if (!name.trim()) return;
      onChange([...value, { isLocal: true, name: name.trim(), propertyType: localType, isRequiredForCompletion }]);
    } else {
      if (!property) return;
      onChange([...value, { isLocal: false, internalName: property.internalName, isRequiredForCompletion }]);
    }
    setName("");
    setRemoteName("");
    setProperty(null);
    setRequired("");
    setError("");
  }

  const canAdd = required !== "" && (origin === "local" ? !!name.trim() : !!property);
  return <fieldset className={styles.special} disabled={disabled || searching}>
    <legend>Propiedades especiales</legend>
    <p>Agrega los datos adicionales que se utilizarán al completar actividades.</p>
    {value.length > 0 && <ul className={styles.properties}>
      {value.map((item, index) => {
        const label = item.isLocal ? item.name : item.internalName;
        return <li key={`${label}-${index}`}>
          <span>{label} · {item.isRequiredForCompletion ? "Requerida" : "Opcional"}</span>
          <button className={styles.removeButton} type="button" aria-label={`Quitar ${label}`} onClick={() => onChange(value.filter((_, itemIndex) => itemIndex !== index))}>Quitar</button>
        </li>;
      })}
    </ul>}
    <label htmlFor={`${id}-origin`}>Origen de la propiedad</label>
    <select id={`${id}-origin`} value={origin} onChange={event => {
      setOrigin(event.target.value as "local" | "remote"); setProperty(null); setError("");
    }}><option value="local">Local</option><option value="remote">Vinculada a HubSpot</option></select>
    {origin === "local" ? <>
      <label htmlFor={`${id}-name`}>Nombre de la propiedad</label>
      <input id={`${id}-name`} value={name} onChange={event => setName(event.target.value)} />
      <label htmlFor={`${id}-type`}>Tipo de dato</label>
      <select id={`${id}-type`} value={localType} onChange={event => setLocalType(event.target.value as "text" | "textarea")}>
        <option value="text">Texto</option><option value="textarea">Texto de varias líneas</option>
      </select>
    </> : <>
      <label htmlFor={`${id}-remote`}>Nombre interno de la propiedad</label>
      <div className={styles.search}>
        <input id={`${id}-remote`} value={remoteName} onChange={event => { setRemoteName(event.target.value); setProperty(null); setError(""); }} />
        <button className={styles.secondaryButton} type="button" disabled={!remoteName.trim()} onClick={() => void search()}>{searching ? "Buscando…" : "Buscar propiedad especial"}</button>
      </div>
      {property && <div className={styles.remoteDetails}>
        <p><strong>Nombre:</strong> {property.name} · <strong>Tipo:</strong> {property.propertyType}</p>
        {property.options && <><p>Opciones:</p><ul>{property.options.map(option => <li key={option.value}>{option.label}{option.hidden ? " (oculta)" : ""}</li>)}</ul></>}
      </div>}
      {error && <p role="alert">{error}</p>}
    </>}
    <label htmlFor={`${id}-required`}>¿Es requerida para completar la actividad?</label>
    <select id={`${id}-required`} value={required} onChange={event => setRequired(event.target.value as "" | "true" | "false")}>
      <option value="">Selecciona una opción</option><option value="true">Requerida</option><option value="false">Opcional</option>
    </select>
    <div><button className={styles.secondaryButton} type="button" disabled={!canAdd} onClick={add}>Agregar propiedad</button></div>
  </fieldset>;
}
