import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { recall, remember } from "../storage";
import { api, ApiError, type Chat, type ExpenseDraft, unwrap } from "./client";

const chatKey = (projectId: string, id: string) => ["chats", projectId, id];

export type DraftAction = "confirm" | "discard" | "undo";

/** What a person does with an expense the assistant wrote down. A refusal means it changed meanwhile, so it is read again. */
export function useDraftAction(projectId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ draft, action }: { draft: ExpenseDraft; action: DraftAction }) => {
      const params = { path: { id: draft.id } };
      return unwrap(
        action === "confirm"
          ? api.POST("/expense-drafts/{id}/confirm", { params, body: { version: draft.version } })
          : action === "discard"
            ? api.POST("/expense-drafts/{id}/discard", { params })
            : api.POST("/expense-drafts/{id}/undo", { params }),
      );
    },
    onSuccess: (changed) => {
      queryClient.setQueriesData<Chat>({ queryKey: ["chats", projectId] }, (chat) =>
        chat === undefined
          ? chat
          : {
              ...chat,
              messages: chat.messages.map((message) => ({
                ...message,
                drafts: message.drafts.map((draft) => (draft.id === changed.id ? changed : draft)),
              })),
            },
      );
      void queryClient.invalidateQueries({ queryKey: ["projects"] });
    },
    onError: () => queryClient.invalidateQueries({ queryKey: ["chats", projectId] }),
    meta: { quiet: true },
  });
}

/** The conversation this browser is in, one per project. It is saved on the server; here only its ID is remembered. */
export function useChat(projectId: string) {
  const queryClient = useQueryClient();
  const storageKey = `chat.${projectId}`;
  const [id, setId] = useState(recall(storageKey) ?? "");
  const open = (next: string) => {
    remember(storageKey, next);
    setId(next);
  };

  const chat = useQuery({
    queryKey: chatKey(projectId, id),
    queryFn: () => unwrap(api.GET("/projects/{projectId}/chats/{id}", { params: { path: { projectId, id } } })),
    enabled: id !== "",
    retry: (failures, error) => failures < 1 && !(error instanceof ApiError && error.status === 404),
  });
  const ask = useMutation({
    mutationFn: (text: string) =>
      unwrap(api.POST("/projects/{projectId}/chats", { params: { path: { projectId } }, body: { text, conversationId: id === "" ? null : id } })),
    onSuccess: (answered) => {
      queryClient.setQueryData(chatKey(projectId, answered.id), answered);
      open(answered.id);
    },
    meta: { quiet: true },
  });

  const isGone = chat.error instanceof ApiError && chat.error.status === 404;
  return {
    messages: id === "" || isGone ? [] : (chat.data?.messages ?? []),
    isLoading: id !== "" && chat.isPending,
    ask,
    isGone,
    startNew: () => {
      ask.reset();
      open("");
    },
  };
}
