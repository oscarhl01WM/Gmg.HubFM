"use client";

import { useState } from "react";
import { createActivityType, lookupActivityProperty, type ActivityPropertyMetadata, type NewSpecialProperty } from "./activity-types-client";
import { SpecialPropertiesForm } from "./special-properties-form";
import styles from "./activity-type-form.module.css";

type Props = { onCreated?: () => void; onCancel?: () => void; embedded?: boolean };

export function ActivityTypeForm({ onCreated, onCancel, embedded = false }: Props) {
  const [internalName, setInternalName] = useState("");
  const [property, setProperty] = useState<ActivityPropertyMetadata | null>(null);
  const [specialProperties, setSpecialProperties] = useState<NewSpecialProperty[]>([]);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function search() {
    if (!internalName.trim() || busy) return;
    setBusy(true);
    setError("");
    setMessage("");
    setProperty(null);
    try {
      setProperty(await lookupActivityProperty(internalName.trim()));
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "No fue posible buscar la propiedad.");
    } finally { setBusy(false); }
  }

  async function create(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!property || busy) return;
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await createActivityType({ internalName: property.internalName, specialProperties });
      setProperty(null);
      setInternalName("");
      setSpecialProperties([]);
      setMessage("Tipo creado correctamente.");
      onCreated?.();
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : "No fue posible crear el tipo.");
    } finally { setBusy(false); }
  }

  return <section className={embedded ? styles.embedded : `panel ${styles.panel}`} aria-labelledby="create-activity-type-title">
    <h2 id="create-activity-type-title">Crear tipo de actividad</h2>
    <p id="activity-type-description">Busca una propiedad de negocio por su nombre interno en HubSpot.</p>
    <form className={`hub-form ${styles.form}`} onSubmit={event => void create(event)}>
      <label htmlFor="activity-property-name">Nombre interno de HubSpot</label>
      <div className={styles.search}>
        <input id="activity-property-name" value={internalName} disabled={busy}
          onChange={event => { setInternalName(event.target.value); setProperty(null); setError(""); setMessage(""); }} />
        <button className={styles.secondaryButton} type="button" disabled={busy || !internalName.trim()} onClick={() => void search()}>
          {busy && !property ? "Buscando…" : "Buscar propiedad"}
        </button>
      </div>
      {property && <dl className={styles.metadata}>
        <div><dt>Nombre visible</dt><dd>{property.name}</dd></div>
        <div><dt>Tipo de dato</dt><dd>{property.propertyType}</dd></div>
      </dl>}
      {property && <SpecialPropertiesForm value={specialProperties} onChange={setSpecialProperties} disabled={busy} />}
      {error && <p role="alert">{error}</p>}
      {message && <p role="status">{message}</p>}
      <div className={styles.actions}>
        {onCancel && <button className={styles.cancelButton} type="button" onClick={onCancel}>Cancelar</button>}
        <button className={styles.primaryButton} type="submit" disabled={busy || !property}>{busy && property ? "Guardando…" : "Crear tipo"}</button>
      </div>
    </form>
  </section>;
}
