import { OwnedCoverages } from "./owned-coverages";
import { ReceivedCoverages } from "./received-coverages";
import styles from "./coverage.module.css";

export function CoveragePage() {
  return <div className={styles.page}><h1>Cobertura temporal</h1><OwnedCoverages /><ReceivedCoverages /></div>;
}
