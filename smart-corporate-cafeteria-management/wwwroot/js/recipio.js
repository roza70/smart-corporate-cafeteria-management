(() => {
    "use strict";
    const app = document.getElementById("recipio-app");
    if (!app) return;
    const thread = document.getElementById("recipio-thread");
    const messages = document.getElementById("recipio-messages");
    const welcome = document.getElementById("recipio-welcome");
    const form = document.getElementById("recipio-form");
    const input = document.getElementById("recipio-input");
    const sendButton = document.getElementById("recipio-send");
    const composerNewChat = document.getElementById("recipio-new-chat-composer");
    const micButton = document.getElementById("recipio-mic");
    const micCancelButton = document.getElementById("recipio-mic-cancel");
    const listeningStatus = document.getElementById("recipio-listening-status");
    const micLanguage = document.getElementById("recipio-mic-language");
    const outputVoiceSelect = document.getElementById("recipio-output-voice");
    const voiceMode = document.getElementById("recipio-voice-mode");
    const voiceModeToggle = document.getElementById("recipio-voice-mode-toggle");
    const voiceExitButton = document.getElementById("recipio-voice-exit");
    const voiceActionButton = document.getElementById("recipio-voice-action");
    const voiceStatus = document.getElementById("recipio-voice-status");
    const voiceTranscript = document.getElementById("recipio-voice-transcript");
    const continueListening = document.getElementById("recipio-continuous");
    const thinking = document.getElementById("recipio-thinking");
    const errorBox = document.getElementById("recipio-error");
    const conversations = document.getElementById("recipio-conversations");
    const token = app.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
    const sendUrl = app.dataset.sendUrl || "/Recipio/Send";
    const historyBase = app.dataset.historyUrl || "/Recipio/History";
    const deleteUrl = app.dataset.deleteUrl || "/Recipio/Delete";
    let activeConversationId = null;
    let busy = false;
    let activeUtterance = null;
    let activeSpeechControls = null;
    let speechRate = 1;
    let speechMuted = false;
    let speechSequence = 0;
    let speechChunks = [];
    let recognition = null;
    let listening = false;
    let recognitionPurpose = "composer";
    let recognitionBase = "";
    let recognitionFinal = "";
    let recognitionHasFinal = false;
    let recognitionCancelled = false;
    let recognitionFailure = "";
    let voiceModeActive = false;

    const isNearBottom = () => thread.scrollHeight - thread.scrollTop - thread.clientHeight < 100;
    const scrollToBottom = () => { thread.scrollTop = thread.scrollHeight; };
    const showError = (message) => {
        const follow = isNearBottom();
        errorBox.textContent = message;
        errorBox.hidden = false;
        if (follow) scrollToBottom();
    };
    const clearError = () => { errorBox.hidden = true; errorBox.textContent = ""; };
    const formatTime = (value) => {
        const date = value ? new Date(value) : new Date();
        return Number.isNaN(date.getTime()) ? "" : date.toLocaleTimeString([], { hour: "numeric", minute: "2-digit" });
    };

    function cleanSpeechText(value) {
        return String(value || "")
            .replace(/!\[([^\]]*)\]\([^)]+\)/g, "$1")
            .replace(/\[([^\]]+)\]\(https?:\/\/[^)]+\)/gi, "$1")
            .replace(/https?:\/\/\S+/gi, "")
            .replace(/^\s*(sources?|references?|citations?)\s*:\s*.*$/gim, "")
            .replace(/\[(?:\d+|source\s*\d+)\]/gi, "")
            .replace(/^\s{0,3}#{1,6}\s*/gm, "")
            .replace(/```[\s\S]*?```/g, " code omitted ")
            .replace(/[`*_~]/g, "")
            .replace(/^\s*>\s?/gm, "")
            .replace(/\s+/g, " ")
            .trim();
    }
    function splitSpeechText(value) {
        const chunks = [];
        let remaining = value;
        while (remaining.length > 900) {
            let cut = remaining.lastIndexOf(" ", 900);
            if (cut < 450) cut = 900;
            chunks.push(remaining.slice(0, cut).trim());
            remaining = remaining.slice(cut).trim();
        }
        if (remaining) chunks.push(remaining);
        return chunks;
    }
    function stopSpeech() {
        speechSequence++;
        speechChunks = [];
        if ("speechSynthesis" in window) window.speechSynthesis.cancel();
        activeUtterance = null;
        if (activeSpeechControls) updateSpeechState(activeSpeechControls, "stopped");
        activeSpeechControls = null;
    }
    function updateSpeechState(controls, state) {
        if (!controls) return;
        controls.dataset.state = state;
        const play = controls.querySelector('[data-speech-action="play"]');
        const status = controls.querySelector("[data-speech-status]");
        if (play) play.innerHTML = state === "paused" ? '<i class="bi bi-play-fill"></i> Resume' : '<i class="bi bi-play-fill"></i> Play';
        if (status) status.textContent = state === "speaking" ? "Speaking" : state === "paused" ? "Paused" : "Ready";
    }
    function populateVoiceSelector(select) {
        if (!select || !("speechSynthesis" in window)) return;
        const selected = select.value;
        select.replaceChildren(new Option("Default voice", ""));
        window.speechSynthesis.getVoices().forEach((voice, index) => {
            select.add(new Option(voice.name + " · " + voice.lang, voice.voiceURI || String(index)));
        });
        if (Array.from(select.options).some((option) => option.value === selected)) select.value = selected;
    }
    function refreshVoiceSelectors() {
        populateVoiceSelector(outputVoiceSelect);
        document.querySelectorAll("#recipio-app [data-speech-voice]").forEach(populateVoiceSelector);
    }
    if ("speechSynthesis" in window) {
        refreshVoiceSelectors();
        window.speechSynthesis.addEventListener?.("voiceschanged", refreshVoiceSelectors);
    }
    function speakNextChunk(sequence, controls, voiceIndex) {
        if (sequence !== speechSequence) return;
        if (speechChunks.length === 0) {
            updateSpeechState(controls, "stopped");
            activeUtterance = null;
            activeSpeechControls = null;
            if (voiceModeActive) {
                if (continueListening.checked) startRecognition("voice");
                else setVoiceStatus("Recipio finished speaking.", false);
            }
            return;
        }
        const utterance = new SpeechSynthesisUtterance(speechChunks.shift());
        utterance.rate = speechRate;
        utterance.volume = speechMuted ? 0 : 1;
        if (voiceIndex !== "") {
            const voices = window.speechSynthesis.getVoices();
            utterance.voice = voices.find((voice) => voice.voiceURI === voiceIndex) || voices[Number(voiceIndex)] || null;
        }
        activeUtterance = utterance;
        utterance.onend = () => speakNextChunk(sequence, controls, voiceIndex);
        utterance.onerror = () => {
            if (sequence !== speechSequence) return;
            updateSpeechState(controls, "stopped");
            activeUtterance = null;
            activeSpeechControls = null;
            if (voiceModeActive) setVoiceStatus("Speech playback stopped. You can try listening again.", false);
        };
        window.speechSynthesis.speak(utterance);
    }
    function startSpeech(text, controls) {
        if (!("speechSynthesis" in window) || !("SpeechSynthesisUtterance" in window)) {
            showError("Text-to-Speech is not available in this browser.");
            return;
        }
        stopSpeech();
        speechChunks = splitSpeechText(cleanSpeechText(text));
        if (!speechChunks.length) {
            showError("There is no readable response text to speak.");
            return;
        }
        activeSpeechControls = controls;
        updateSpeechState(controls, "speaking");
        const messageVoice = controls.querySelector("[data-speech-voice]").value;
        speakNextChunk(speechSequence, controls, messageVoice || outputVoiceSelect?.value || "");
    }
    function makeSpeechControls(text) {
        const controls = document.createElement("div");
        controls.className = "recipio-speech";
        controls.innerHTML = '<button type="button" data-speech-action="play" title="Play or resume response"><i class="bi bi-play-fill"></i> Play</button>' +
            '<button type="button" data-speech-action="replay" title="Replay from the beginning"><i class="bi bi-arrow-repeat"></i></button>' +
            '<button type="button" data-speech-action="pause" title="Pause speech"><i class="bi bi-pause-fill"></i></button>' +
            '<button type="button" data-speech-action="stop" title="Stop speech"><i class="bi bi-stop-fill"></i></button>' +
            '<button type="button" data-speech-action="mute" title="Mute or unmute"><i class="bi bi-volume-up"></i></button>' +
            '<label>Speed <input data-speech-rate type="range" min="0.7" max="1.4" step="0.1" value="1" aria-label="Speech speed"></label>' +
            '<select data-speech-voice aria-label="Speech voice"><option value="">Default voice</option></select>' +
            '<span class="recipio-speech-status" data-speech-status aria-live="polite">Ready</span>';
        controls.dataset.speechText = text;
        const voiceSelect = controls.querySelector("[data-speech-voice]");
        populateVoiceSelector(voiceSelect);
        controls.addEventListener("click", (event) => {
            const button = event.target.closest("[data-speech-action]");
            if (!button) return;
            const action = button.dataset.speechAction;
            if (action === "play") {
                if (activeSpeechControls === controls && window.speechSynthesis?.paused) {
                    window.speechSynthesis.resume();
                    updateSpeechState(controls, "speaking");
                } else startSpeech(controls.dataset.speechText, controls);
            } else if (action === "replay") startSpeech(controls.dataset.speechText, controls);
            else if (action === "pause" && activeSpeechControls === controls && window.speechSynthesis?.speaking) {
                window.speechSynthesis.pause();
                updateSpeechState(controls, "paused");
            } else if (action === "stop" && activeSpeechControls === controls) stopSpeech();
            else if (action === "mute") {
                speechMuted = !speechMuted;
                button.innerHTML = speechMuted ? '<i class="bi bi-volume-mute"></i>' : '<i class="bi bi-volume-up"></i>';
                if (activeUtterance) activeUtterance.volume = speechMuted ? 0 : 1;
            }
        });
        controls.querySelector("[data-speech-rate]").addEventListener("input", (event) => {
            speechRate = Number(event.target.value) || 1;
            if (activeUtterance) activeUtterance.rate = speechRate;
        });
        return controls;
    }
    function setVoiceStatus(text, active) {
        if (!voiceStatus) return;
        voiceStatus.textContent = text;
        voiceStatus.classList.toggle("is-active", Boolean(active));
    }
    function setListeningUi(active, purpose, message) {
        listeningStatus.textContent = message || (active ? "Listening…" : "Ready");
        micButton.classList.toggle("is-listening", active && purpose === "composer");
        micButton.setAttribute("aria-pressed", String(active && purpose === "composer"));
        micButton.setAttribute("aria-label", active && purpose === "composer" ? "Stop voice input" : "Start voice input");
        micCancelButton.hidden = !(active && purpose === "composer");
        const voiceListening = active && purpose === "voice";
        voiceActionButton.classList.toggle("is-listening", voiceListening);
        const actionText = voiceActionButton.querySelector("span");
        if (actionText) actionText.textContent = voiceListening ? "Stop and send" : "Start listening";
    }
    function startRecognition(purpose) {
        const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
        if (!Recognition) {
            const message = "Speech recognition is not supported by this browser. You can still type to Recipio.";
            if (purpose === "voice") setVoiceStatus(message, false); else showError(message);
            return;
        }
        if (!window.isSecureContext) {
            const message = "Microphone access requires HTTPS or localhost.";
            if (purpose === "voice") setVoiceStatus(message, false); else showError(message);
            return;
        }
        if (busy) {
            const message = "Please wait for Recipio to finish the current answer.";
            if (purpose === "voice") setVoiceStatus(message, false); else showError(message);
            return;
        }
        if (listening && recognition) {
            if (recognitionPurpose === purpose) return;
            stopRecognition(true);
            window.setTimeout(() => {
                if (purpose === "voice" ? voiceModeActive : !voiceModeActive) startRecognition(purpose);
            }, 180);
            return;
        }
        stopSpeech();
        recognitionPurpose = purpose;
        recognitionBase = input.value.trim();
        recognitionFinal = "";
        recognitionHasFinal = false;
        recognitionCancelled = false;
        recognitionFailure = "";
        const currentRecognition = new Recognition();
        recognition = currentRecognition;
        currentRecognition.lang = micLanguage.value || "en-US";
        currentRecognition.interimResults = true;
        currentRecognition.continuous = false;
        currentRecognition.onstart = () => {
            listening = true;
            clearError();
            setListeningUi(true, purpose);
            if (purpose === "voice") setVoiceStatus("Listening. Speak naturally, then pause or press Stop and send.", true);
        };
        currentRecognition.onresult = (event) => {
            let interim = "";
            for (let index = event.resultIndex; index < event.results.length; index++) {
                const transcript = event.results[index][0]?.transcript || "";
                if (event.results[index].isFinal) {
                    recognitionFinal += transcript + " ";
                    recognitionHasFinal = true;
                } else interim += transcript;
            }
            const spokenText = (recognitionBase ? recognitionBase + " " : "") + recognitionFinal + interim;
            input.value = spokenText.trim();
            input.dispatchEvent(new Event("input", { bubbles: true }));
            if (purpose === "voice") voiceTranscript.textContent = (recognitionFinal + interim).trim() || "Listening…";
            else listeningStatus.textContent = interim ? "Transcribing…" : "Speech captured";
        };
        currentRecognition.onerror = (event) => {
            listening = false;
            const errors = {
                "not-allowed": "Microphone permission was denied. Allow microphone access in your browser settings and try again.",
                "service-not-allowed": "The browser speech service is unavailable for this site.",
                "audio-capture": "No microphone was found. Connect a microphone and try again.",
                "language-not-supported": "This browser does not support the selected speech language. Choose another language and try again.",
                "language-unavailable": "The selected speech language is unavailable right now. Choose another language and try again.",
                "network": "Speech recognition could not reach the browser speech service. Check your connection and try again."
            };
            if (event.error !== "aborted" && !recognitionCancelled) {
                const message = errors[event.error] || "Speech recognition stopped. You can type your message instead.";
                recognitionFailure = message;
                if (purpose === "voice") setVoiceStatus(message, false); else showError(message);
            }
        };
        currentRecognition.onend = () => {
            listening = false;
            if (recognition === currentRecognition) recognition = null;
            setListeningUi(false, purpose, recognitionCancelled ? "Canceled" : recognitionHasFinal ? "Transcription ready" : "Ready");
            if (recognitionCancelled) {
                recognitionCancelled = false;
                if (purpose === "voice") setVoiceStatus("Listening canceled.", false);
                return;
            }
            if (recognitionFailure) {
                if (purpose === "voice") setVoiceStatus(recognitionFailure, false);
                recognitionFailure = "";
                return;
            }
            if (purpose === "voice") {
                voiceTranscript.textContent = recognitionFinal.trim() || "No speech was captured.";
                if (recognitionHasFinal && recognitionFinal.trim() && voiceModeActive) {
                    voiceSubmitting = true;
                    input.value = recognitionFinal.trim();
                    input.dispatchEvent(new Event("input", { bubbles: true }));
                    setVoiceStatus("Sending your transcription to Recipio…", true);
                    window.setTimeout(() => { voiceSubmitting = false; form.requestSubmit(); }, 0);
                } else if (voiceModeActive) setVoiceStatus("No speech was captured. Start listening to try again.", false);
            }
        };
        setListeningUi(true, purpose, "Requesting microphone…");
        try { currentRecognition.start(); }
        catch (error) {
            listening = false;
            recognition = null;
            setListeningUi(false, purpose, "Ready");
            const message = error?.name === "NotAllowedError"
                ? "Microphone permission was denied. Allow microphone access in your browser settings and try again."
                : "Could not start speech recognition. Try again or type your message.";
            if (purpose === "voice") setVoiceStatus(message, false); else showError(message);
        }
    }
    function stopRecognition(cancel) {
        if (!recognition) return;
        recognitionCancelled = Boolean(cancel);
        if (cancel) {
            input.value = recognitionBase;
            input.dispatchEvent(new Event("input", { bubbles: true }));
            if (recognitionPurpose === "voice") voiceTranscript.textContent = "Recording canceled.";
            recognition.abort();
        } else recognition.stop();
    }
    function enterVoiceMode() {
        voiceModeActive = true;
        voiceMode.hidden = false;
        voiceTranscript.textContent = "Your transcription will appear here.";
        setVoiceStatus("Voice mode is ready when you are.", false);
        voiceActionButton.focus();
    }
    function exitVoiceMode() {
        voiceModeActive = false;
        continueListening.checked = false;
        stopRecognition(true);
        stopSpeech();
        voiceMode.hidden = true;
        voiceModeToggle.focus();
    }
    function addMessage(role, content, timestamp, sources = [], usedGrounding = false, allowAutoScroll = true, allowAutoSpeak = true) {
        const followLatest = allowAutoScroll && isNearBottom();
        const item = document.createElement("article");
        item.className = "recipio-message " + (role === "user" ? "is-user" : "is-assistant");
        const avatar = document.createElement("div");
        avatar.className = "recipio-avatar";
        avatar.innerHTML = role === "user" ? '<i class="bi bi-person-fill"></i>' : '<i class="bi bi-egg-fried"></i>';
        avatar.setAttribute("aria-hidden", "true");
        const body = document.createElement("div");
        body.className = "recipio-message-content";
        const meta = document.createElement("div");
        meta.className = "recipio-message-meta";
        meta.textContent = (role === "user" ? "You" : "Recipio") + " · " + formatTime(timestamp);
        const bubble = document.createElement("div");
        bubble.className = "recipio-bubble";
        bubble.textContent = content;
        body.append(meta, bubble);
        if (role === "assistant") {
            if (sources && sources.length) {
                const sourceList = document.createElement("div");
                sourceList.className = "recipio-sources";
                sources.forEach((source) => {
                    try {
                        const url = new URL(source.url);
                        if (url.protocol !== "https:") return;
                        const link = document.createElement("a");
                        link.className = "recipio-source";
                        link.href = url.href;
                        link.target = "_blank";
                        link.rel = "noopener noreferrer";
                        link.innerHTML = '<i class="bi bi-box-arrow-up-right"></i>';
                        const label = document.createElement("span");
                        label.textContent = source.title || url.hostname;
                        link.append(label);
                        sourceList.append(link);
                    } catch { /* ignore invalid provider metadata */ }
                });
                if (sourceList.childElementCount) body.append(sourceList);
            }
            if (usedGrounding) {
                const grounded = document.createElement("div");
                grounded.className = "recipio-grounded";
                grounded.innerHTML = '<i class="bi bi-search"></i> Researched with Google Search grounding';
                body.append(grounded);
            }
            const speechControls = makeSpeechControls(content);
            body.append(speechControls);
            if (voiceModeActive && allowAutoSpeak) startSpeech(content, speechControls);
        }
        item.append(avatar, body);
        messages.append(item);
        welcome.hidden = true;
        if (followLatest) scrollToBottom();
        return item;
    }
    function addConversation(id, title, updated) {
        let row = Array.from(conversations.querySelectorAll("[data-conversation-row]"))
            .find((element) => element.dataset.id === String(id));
        if (!row) {
            row = document.createElement("div");
            row.className = "recipio-conversation-row";
            row.dataset.conversationRow = "";
            row.dataset.id = String(id);
            row.innerHTML = '<button class="recipio-conversation" type="button"><i class="bi bi-chat-left-text"></i><span><strong></strong><small></small></span></button><button class="recipio-delete" type="button" aria-label="Delete conversation"><i class="bi bi-trash3"></i></button>';
            conversations.prepend(row);
        }
        const open = row.querySelector(".recipio-conversation");
        open.dataset.openConversation = String(id);
        open.querySelector("strong").textContent = title;
        open.querySelector("small").textContent = formatTime(updated);
        const del = row.querySelector(".recipio-delete");
        del.dataset.deleteConversation = String(id);
        del.setAttribute("aria-label", "Delete " + title);
        conversations.querySelector(".recipio-no-history")?.remove();
        filterConversations();
    }
    function filterConversations() {
        const term = document.getElementById("recipio-search").value.trim().toLowerCase();
        conversations.querySelectorAll("[data-conversation-row]").forEach((row) => {
            row.hidden = !row.textContent.toLowerCase().includes(term);
        });
    }
    async function openConversation(id) {
        if (busy) return;
        stopRecognition(true);
        stopSpeech();
        clearError();
        try {
            const response = await fetch(historyBase + "?id=" + encodeURIComponent(id), { headers: { "Accept": "application/json" } });
            if (!response.ok) throw new Error(response.status === 404 ? "Conversation not found." : "Could not load this conversation.");
            const history = await response.json();
            activeConversationId = history.conversationId;
            messages.replaceChildren();
            history.messages.forEach((message) => addMessage(message.role, message.content, message.createdAtUtc, message.sources || [], message.usedWebGrounding, false, false));
            welcome.hidden = history.messages.length > 0;
            conversations.querySelectorAll("[data-conversation-row]").forEach((row) => row.classList.toggle("is-active", Number(row.dataset.id) === activeConversationId));
            app.classList.remove("is-sidebar-open");
            syncSidebarState();
            window.requestAnimationFrame(scrollToBottom);
        } catch (error) {
            showError(error.message || "Could not load this conversation.");
        }
    }
    function startNewChat() {
        stopRecognition(true);
        stopSpeech();
        activeConversationId = null;
        messages.replaceChildren();
        welcome.hidden = false;
        conversations.querySelectorAll(".is-active").forEach((row) => row.classList.remove("is-active"));
        clearError();
        input.value = "";
        input.focus();
        app.classList.remove("is-sidebar-open");
        syncSidebarState();
    }
    document.getElementById("recipio-new-chat").addEventListener("click", startNewChat);
    composerNewChat.addEventListener("click", startNewChat);
    document.getElementById("recipio-search").addEventListener("input", filterConversations);
    const menuToggle = document.getElementById("recipio-menu-toggle");
    const mobileLayout = window.matchMedia("(max-width: 680px)");
    function syncSidebarState() {
        const collapsed = !mobileLayout.matches && app.classList.contains("is-sidebar-collapsed");
        const opened = mobileLayout.matches && app.classList.contains("is-sidebar-open");
        menuToggle.setAttribute("aria-expanded", String(!collapsed && (mobileLayout.matches ? opened : true)));
        menuToggle.setAttribute("aria-label", mobileLayout.matches
            ? opened ? "Close conversations" : "Open conversations"
            : collapsed ? "Expand conversation sidebar" : "Collapse conversation sidebar");
        menuToggle.innerHTML = mobileLayout.matches
            ? '<i class="bi bi-list"></i>'
            : '<i class="bi bi-layout-sidebar-inset"></i>';
    }
    try {
        if (!mobileLayout.matches && sessionStorage.getItem("recipio-sidebar-collapsed") === "true")
            app.classList.add("is-sidebar-collapsed");
    } catch { /* storage may be disabled */ }
    syncSidebarState();
    menuToggle.addEventListener("click", () => {
        if (mobileLayout.matches) app.classList.toggle("is-sidebar-open");
        else {
            app.classList.toggle("is-sidebar-collapsed");
            try { sessionStorage.setItem("recipio-sidebar-collapsed", String(app.classList.contains("is-sidebar-collapsed"))); }
            catch { /* keep the current in-page state */ }
        }
        syncSidebarState();
    });
    mobileLayout.addEventListener?.("change", () => {
        app.classList.remove("is-sidebar-open");
        syncSidebarState();
    });
    app.querySelector(".recipio-mobile-close").addEventListener("click", () => {
        app.classList.remove("is-sidebar-open");
        syncSidebarState();
    });
    app.addEventListener("click", (event) => {
        if (mobileLayout.matches && app.classList.contains("is-sidebar-open") && event.target === app) {
            app.classList.remove("is-sidebar-open");
            syncSidebarState();
        }
    });
    micButton.addEventListener("click", () => {
        if (listening && recognitionPurpose === "composer") stopRecognition(false);
        else startRecognition("composer");
    });
    micCancelButton.addEventListener("click", () => stopRecognition(true));
    voiceModeToggle.addEventListener("click", enterVoiceMode);
    voiceExitButton.addEventListener("click", exitVoiceMode);
    voiceActionButton.addEventListener("click", () => {
        if (listening && recognitionPurpose === "voice") {
            stopRecognition(false);
            setVoiceStatus("Finishing transcription…", true);
        } else {
            if (activeSpeechControls && "speechSynthesis" in window && window.speechSynthesis.speaking)
                stopSpeech();
            startRecognition("voice");
        }
    });
    voiceMode.addEventListener("click", (event) => { if (event.target === voiceMode) exitVoiceMode(); });
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && !voiceMode.hidden) exitVoiceMode();
    });
    conversations.addEventListener("click", async (event) => {
        const deleteButton = event.target.closest("[data-delete-conversation]");
        if (deleteButton) {
            event.stopPropagation();
            const id = deleteButton.dataset.deleteConversation;
            if (!window.confirm("Delete this conversation and its messages?")) return;
            const url = new URL(deleteUrl, window.location.origin);
            url.searchParams.set("id", id);
            try {
                const response = await fetch(url, { method: "POST", headers: { "RequestVerificationToken": token } });
                if (!response.ok) throw new Error(response.status === 404 ? "Conversation not found." : "Could not delete this conversation.");
                deleteButton.closest("[data-conversation-row]")?.remove();
                if (Number(id) === activeConversationId) {
                    stopRecognition(true);
                    stopSpeech();
                    activeConversationId = null;
                    messages.replaceChildren();
                    welcome.hidden = false;
                }
            } catch (error) { showError(error.message || "Could not delete this conversation."); }
            return;
        }
        const openButton = event.target.closest("[data-open-conversation]");
        if (openButton) openConversation(openButton.dataset.openConversation);
    });
    document.querySelectorAll("[data-prompt]").forEach((button) => button.addEventListener("click", () => {
        input.value = button.dataset.prompt || "";
        input.focus();
        input.dispatchEvent(new Event("input"));
    }));
    input.addEventListener("input", () => {
        input.style.height = "auto";
        input.style.height = Math.min(input.scrollHeight, 150) + "px";
    });
    input.addEventListener("keydown", (event) => {
        if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            form.requestSubmit();
        }
    });
    form.addEventListener("submit", async (event) => {
        event.preventDefault();
        if (busy) return;
        const message = input.value.trim();
        if (!message) { input.focus(); return; }
        busy = true;
        clearError();
        addMessage("user", message, new Date().toISOString());
        input.value = "";
        input.style.height = "auto";
        sendButton.disabled = true;
        thinking.hidden = false;
        scrollToBottom();
        try {
            const response = await fetch(sendUrl, {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                body: JSON.stringify({ conversationId: activeConversationId, message: message })
            });
            let payload;
            try {
                payload = await response.json();
            } catch {
                throw new Error(response.ok
                    ? "Recipio returned an empty or unreadable response. Please try again."
                    : "Recipio could not answer right now. Please try again.");
            }
            if (!response.ok) {
                const errorMessage = typeof payload?.error === "string" && payload.error.trim()
                    ? payload.error.trim()
                    : "Recipio could not answer right now. Please try again.";
                throw new Error(errorMessage);
            }
            if (typeof payload?.answer !== "string" || !payload.answer.trim()) {
                throw new Error("Recipio returned an empty answer. Please try again.");
            }
            const answer = payload.answer.trim();
            const sources = Array.isArray(payload.sources) ? payload.sources : [];
            addMessage("assistant", answer, new Date().toISOString(), sources, payload.usedWebGrounding);
            activeConversationId = payload.conversationId;
            addConversation(payload.conversationId, payload.title, new Date().toISOString());
            conversations.querySelectorAll("[data-conversation-row]").forEach((row) => row.classList.toggle("is-active", Number(row.dataset.id) === activeConversationId));
        } catch (error) {
            showError(error.message || "Recipio could not answer right now. Your message remains visible above; you can try again.");
        } finally {
            busy = false;
            sendButton.disabled = false;
            thinking.hidden = true;
            if (voiceModeActive && continueListening.checked && !activeSpeechControls) {
                window.setTimeout(() => { if (voiceModeActive && continueListening.checked && !listening) startRecognition("voice"); }, 250);
            } else if (!voiceModeActive) input.focus();
        }
    });
    window.addEventListener("pagehide", stopSpeech);
})();
