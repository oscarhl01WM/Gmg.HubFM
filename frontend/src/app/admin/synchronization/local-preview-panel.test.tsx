import { fireEvent, render, screen } from "@testing-library/react";
import { LocalPreviewPanel } from "./local-preview-panel";
import {
  LocalPreviewError,
  runLocalPreview,
  type LocalPreviewReport,
} from "@/shared/utils/local-preview-api/local-preview-api";

jest.mock("@/shared/utils/local-preview-api/local-preview-api", () => ({
  ...jest.requireActual("@/shared/utils/local-preview-api/local-preview-api"),
  runLocalPreview: jest.fn(),
}));

const report: LocalPreviewReport = {
  isComplete: true,
  environment: "Development",
  pipelineId: "default",
  total: 2,
  archived: 0,
  active: 1,
  historical: 1,
  unknownState: 0,
  noContact: 0,
  oneContact: 2,
  multipleContacts: 0,
  activeConflicts: 0,
  failure: null,
  failureStage: null,
  failureArchived: null,
};
const run = jest.mocked(runLocalPreview);
afterEach(() => jest.resetAllMocks());

it("shows the read-only result without implying records were created", async () => {
  run.mockResolvedValue(report);
  render(<LocalPreviewPanel />);
  fireEvent.click(screen.getByRole("button", { name: "Ejecutar lectura" }));
  expect(await screen.findByText("Lectura completada")).toBeInTheDocument();
  expect(
    screen.getByText("Negocios encontrados").nextSibling,
  ).toHaveTextContent("2");
  expect(screen.getByText(/No se modificaron estudiantes/)).toBeInTheDocument();
  expect(screen.getByText(/negocios archivados ni activos/)).toBeInTheDocument();
  expect(screen.queryByText("Archivados")).not.toBeInTheDocument();
  expect(screen.queryByText("Creados")).not.toBeInTheDocument();
});

it("identifies incomplete results", async () => {
  run.mockResolvedValue({
    ...report,
    isComplete: false,
    activeConflicts: null,
    failure: "Network",
  });
  render(<LocalPreviewPanel />);
  fireEvent.click(screen.getByRole("button", { name: "Ejecutar lectura" }));
  expect(await screen.findByText("Lectura incompleta")).toBeInTheDocument();
  expect(screen.getByText(/conteos son parciales/)).toBeInTheDocument();
});

it("disables duplicate requests while loading", async () => {
  run.mockReturnValue(new Promise(() => {}));
  render(<LocalPreviewPanel />);
  const button = screen.getByRole("button", { name: "Ejecutar lectura" });
  fireEvent.click(button);
  fireEvent.click(button);
  expect(button).toBeDisabled();
  expect(run).toHaveBeenCalledTimes(1);
  expect(screen.getByRole("status")).toHaveTextContent("Consultando HubSpot");
});

it("shows safe errors", async () => {
  run.mockRejectedValue(
    new LocalPreviewError("No fue posible conectar con la API local."),
  );
  render(<LocalPreviewPanel />);
  fireEvent.click(screen.getByRole("button", { name: "Ejecutar lectura" }));
  expect(await screen.findByRole("alert")).toHaveTextContent(
    "No fue posible conectar",
  );
});
