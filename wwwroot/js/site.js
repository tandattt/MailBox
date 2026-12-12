(() => {
  document.querySelectorAll("[data-theme-toggle]").forEach(button =>
    button.addEventListener("click", () => {
      const next = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
      document.documentElement.dataset.theme = next;
      try { localStorage.setItem("mailbox_theme", next); } catch {}
    }));
  const toast = document.getElementById("toast");
  let toastTimer;
  function notify(message) {
    if (!toast) return;
    toast.textContent = message;
    toast.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.remove("show"), 2500);
  }

  async function copy(text) {
    try {
      await navigator.clipboard.writeText(text);
      notify("Đã copy vào clipboard");
    } catch {
      notify("Không thể copy. Hãy dùng HTTPS hoặc localhost.");
    }
  }

  document.querySelectorAll("[data-copy]").forEach(button =>
    button.addEventListener("click", () => copy(button.dataset.copy)));
  document.querySelectorAll("[data-copy-push-token]").forEach(button =>
    button.addEventListener("click", () => {
      if (["localhost", "127.0.0.1"].includes(location.hostname)) {
        notify("Hãy mở Mailbox qua domain công khai trước khi copy Push endpoint.");
        return;
      }
      const endpoint = new URL("/gmail/push", location.origin);
      endpoint.searchParams.set("token", button.dataset.copyPushToken);
      copy(endpoint.href);
    }));
  document.querySelectorAll("[data-copy-target]").forEach(button =>
    button.addEventListener("click", () => copy(document.getElementById(button.dataset.copyTarget)?.textContent || "")));
  document.querySelectorAll("[data-confirm]").forEach(form =>
    form.addEventListener("submit", event => {
      if (!confirm(form.dataset.confirm)) event.preventDefault();
    }));

  document.querySelectorAll("[data-rule-form]").forEach(ruleForm => {
    const webhook = ruleForm.querySelector('[name="WebhookUrl"]');
    const warning = ruleForm.querySelector("[data-webhook-warning]");
    const checkWebhook = () => {
      let message = "";
      try {
        const url = new URL(webhook.value);
        if (url.host === location.host && ["/", "/login", "/gmail/push"].includes(url.pathname.replace(/\/$/, "") || "/")) {
          message = "Đây là URL của Mailbox, không phải endpoint nhận webhook của ứng dụng bạn.";
        }
      } catch {
        // Native URL validation handles incomplete input.
      }
      warning.textContent = message;
      warning.hidden = !message;
      return !message;
    };
    webhook.addEventListener("input", checkWebhook);
    ruleForm.addEventListener("submit", event => {
      if (!checkWebhook()) {
        event.preventDefault();
        webhook.focus();
      }
    });
  });

  const closeEditor = row => {
    const form = row.querySelector(".rule-edit-form");
    if (form) {
      form.reset();
      form.hidden = true;
      const warning = form.querySelector("[data-webhook-warning]");
      if (warning) warning.hidden = true;
    }
    row.querySelector("[data-edit-rule]")?.setAttribute("aria-expanded", "false");
  };
  document.querySelectorAll("[data-edit-rule]").forEach(button => {
    button.addEventListener("click", () => {
      const row = button.closest("[data-rule-row]");
      const form = row.querySelector(".rule-edit-form");
      const opening = form.hidden;
      document.querySelectorAll("[data-rule-row]").forEach(closeEditor);
      if (opening) {
        form.hidden = false;
        button.setAttribute("aria-expanded", "true");
        form.querySelector('[name="SenderEmail"]')?.focus();
      }
    });
  });
  document.querySelectorAll("[data-cancel-edit]").forEach(button => {
    button.addEventListener("click", () => {
      const row = button.closest("[data-rule-row]");
      closeEditor(row);
      row.querySelector("[data-edit-rule]")?.focus();
    });
  });
  document.addEventListener("pointerdown", event => {
    document.querySelectorAll(".action-menu[open]").forEach(menu => {
      if (!menu.contains(event.target)) menu.open = false;
    });
  });
  document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    document.querySelectorAll(".action-menu[open]").forEach(menu => { menu.open = false; });
  });

  const code = document.getElementById("code-example");
  async function loadExample(language) {
    if (!code) return;
    code.textContent = "Đang tải ví dụ...";
    try {
      const response = await fetch(`/examples/${language}.txt`);
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      code.textContent = await response.text();
    } catch {
      code.textContent = "Không thể tải ví dụ code.";
    }
  }
  if (code) {
    loadExample("node");
    document.querySelectorAll("[data-language]").forEach(tab => tab.addEventListener("click", () => {
      document.querySelectorAll("[data-language]").forEach(other => {
        other.classList.remove("active");
        other.setAttribute("aria-selected", "false");
      });
      tab.classList.add("active");
      tab.setAttribute("aria-selected", "true");
      loadExample(tab.dataset.language);
    }));
    document.querySelector(".copy-code")?.addEventListener("click", () => copy(code.textContent));
  }

  document.getElementById("copy-prompt")?.addEventListener("click", () => {
    const fields = document.getElementById("extract-fields").value.trim() ||
      "[LIỆT KÊ CÁC TRƯỜNG CẦN TRÍCH XUẤT]";
    copy(`Viết endpoint POST /api/mail để nhận webhook email từ Mailbox. Payload JSON có eventId, messageId, mailbox, from, to, subject, bodyText, bodyHtml, receivedAtUtc, isTest. Hãy dùng bodyText (fallback từ bodyHtml nếu rỗng) để trích xuất: ${fields}. Chỉ trả về các trường tìm thấy, xử lý trường thiếu rõ ràng. Xác minh X-Mailbox-Signature bằng HMAC-SHA256 của X-Mailbox-Timestamp + "." + raw request body, dùng secret từ biến môi trường MAILBOX_SIGNING_SECRET. Từ chối timestamp lệch quá 5 phút. Dedupe bằng X-Mailbox-Event-Id vì webhook có thể được retry. Trả 2xx khi xử lý thành công, 5xx khi muốn retry. Viết code hoàn chỉnh, chỉ rõ cách chạy và thử bằng payload mẫu.`);
  });
})();
