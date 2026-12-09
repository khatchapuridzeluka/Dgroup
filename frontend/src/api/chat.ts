import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { recall, remember } from "../storage";
import { api, ApiError, unwrap } from "./client";

const chatKey = (projectId: string, id: string) => ["chats", projectId, id];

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
