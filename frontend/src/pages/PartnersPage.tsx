import { useState } from "react";
import { Plus } from "lucide-react";
import { useAddFundingSource, useFunding } from "../api/hooks";
import { FundingSourceForm } from "../components/FundingForms";
import { FundingPanel } from "../components/FundingPanel";
import { ProfitPanel } from "../components/ProfitPanel";
import { useProjectId } from "../components/project";
import { Button, EmptyState, Figure, Loading, LoadError, Modal, PageHeader, Strip } from "../components/ui";
import * as format from "../format";
import { useText } from "../text";

const FormId = "new-source-form";

export function PartnersPage() {
  const t = useText();
  const projectId = useProjectId();
  const funding = useFunding(projectId);
  const [isAdding, setIsAdding] = useState(false);
  if (funding.isPending) {
    return <Loading rows={10} />;
  }

  if (funding.data === undefined) {
    return <LoadError onRetry={() => void funding.refetch()} />;
  }

  const { sources, contributed, returned, balance, interest } = funding.data;
  const partners = sources.filter((source) => source.kind === "Partner");
  const others = sources.filter((source) => source.kind !== "Partner");
  return (
    <div className="flex flex-col gap-5">
      <PageHeader
        title={t.partners.title}
        actions={
          <Button icon={<Plus />} onClick={() => setIsAdding(true)}>
            {t.partners.add}
          </Button>
        }
      />
      {sources.length === 0 ? (
        <EmptyState title={t.partners.emptyTitle} text={t.partners.emptyText} />
      ) : (
        <>
          <Strip>
            <Figure label={t.partners.balance} value={format.roundMoney(balance, "USD")} />
            <Figure label={t.partners.contributed} value={format.roundMoney(contributed, "USD")} />
            <Figure label={t.partners.returned} value={format.roundMoney(returned, "USD")} />
            <Figure label={t.partners.interest} value={format.roundMoney(interest, "USD")} />
          </Strip>
          <div className="grid items-start gap-5 xl:grid-cols-2">
            {[partners, others]
              .filter((group) => group.length > 0)
              .map((group) => (
                <div key={group[0].id} className="flex min-w-0 flex-col gap-5">
                  {group.map((source) => (
                    <FundingPanel key={source.id} source={source} />
                  ))}
                </div>
              ))}
          </div>
        </>
      )}
      <ProfitPanel />
      {isAdding && <AddSource projectId={projectId} onClose={() => setIsAdding(false)} />}
    </div>
  );
}

function AddSource({ projectId, onClose }: { projectId: string; onClose: () => void }) {
  const t = useText();
  const add = useAddFundingSource(projectId);
  const [error, setError] = useState<unknown>(null);
  return (
    <Modal
      title={t.partners.add}
      onClose={onClose}
      footer={
        <>
          <Button variant="subtle" onClick={onClose}>
            {t.common.cancel}
          </Button>
          <Button variant="primary" type="submit" form={FormId} disabled={add.isPending}>
            {t.common.add}
          </Button>
        </>
      }
    >
      <FundingSourceForm id={FormId} error={error} onSubmit={(body) => add.mutateAsync(body).then(onClose, setError)} />
    </Modal>
  );
}
